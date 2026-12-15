using KnowledgeHub.Application.Configurations;
using KnowledgeHub.Application.Exceptions;
using KnowledgeHub.Application.Models.RequestModels;
using KnowledgeHub.Application.Models.ResponseModels;
using KnowledgeHub.Application.TextExtractors;
using KnowledgeHub.DataAccess;
using KnowledgeHub.Domain.Constants;
using KnowledgeHub.Domain.Entities;
using KnowledgeHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace KnowledgeHub.Application.Services;

/// <summary>Upload, list, re-process and delete company documents.</summary>
public interface IDocumentService
{
    /// <summary>Only the documents the current user may see.</summary>
    Task<List<DocumentVM>> GetAllAsync(CancellationToken cancellationToken);

    Task<DocumentVM> UploadAsync(UploadDocumentVM model, CancellationToken cancellationToken);

    Task<DocumentVM> ReprocessAsync(Guid id, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<(Stream Content, string FileName, string ContentType)> GetFileAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Adds the example files from the SampleDocuments folder. Returns how many were added.</summary>
    Task<int> AddSamplesAsync(CancellationToken cancellationToken);
}

public class DocumentService : IDocumentService
{
    private readonly AppDbContext dbContext;
    private readonly IFileStorageService fileStorage;
    private readonly IngestionQueue ingestionQueue;
    private readonly ICurrentUser currentUser;
    private readonly DocumentsConfigs configs;
    private readonly IWebHostEnvironment environment;
    private readonly HashSet<string> supportedFileTypes;

    public DocumentService(
        AppDbContext dbContext,
        IFileStorageService fileStorage,
        IngestionQueue ingestionQueue,
        ICurrentUser currentUser,
        IEnumerable<ITextExtractor> textExtractors,
        IOptions<DocumentsConfigs> options,
        IWebHostEnvironment environment)
    {
        this.dbContext = dbContext;
        this.fileStorage = fileStorage;
        this.ingestionQueue = ingestionQueue;
        this.currentUser = currentUser;
        this.environment = environment;
        configs = options.Value;

        // Supported types come from the registered extractors: add an extractor, and its type is allowed.
        supportedFileTypes = textExtractors.SelectMany(e => e.FileTypes).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public async Task<List<DocumentVM>> GetAllAsync(CancellationToken cancellationToken)
    {
        var documents = await dbContext.Documents
            .AsNoTracking()
            .VisibleTo(currentUser)
            .Include(d => d.UploadedBy)
            .OrderBy(d => d.Department).ThenBy(d => d.FileName)
            .ToListAsync(cancellationToken);

        return documents.Select(DocumentVM.FromEntity).ToList();
    }

    public async Task<DocumentVM> UploadAsync(UploadDocumentVM model, CancellationToken cancellationToken)
    {
        var file = model.File;
        var fileType = Path.GetExtension(file.FileName).TrimStart('.').ToLowerInvariant();

        // 1. Validate
        if (file.Length == 0)
        {
            throw AppException.BadRequest("The file is empty.");
        }

        if (!supportedFileTypes.Contains(fileType))
        {
            throw AppException.BadRequest($"Supported file types: {string.Join(", ", supportedFileTypes.Order())}.");
        }

        if (file.Length > configs.MaxFileSizeMb * 1024L * 1024L)
        {
            throw AppException.BadRequest($"The file is larger than {configs.MaxFileSizeMb} MB.");
        }

        var department = ValidateDepartment(model.Department);

        // 2. Save the file, 3. save the row (Pending), 4. queue it for the background worker
        await using var content = file.OpenReadStream();
        var document = await AddDocumentAsync(content, Path.GetFileName(file.FileName), fileType, file.Length, department, cancellationToken);

        return DocumentVM.FromEntity(document);
    }

    public async Task<DocumentVM> ReprocessAsync(Guid id, CancellationToken cancellationToken)
    {
        var document = await FindAsync(id, cancellationToken);
        if (document.Status == DocumentStatus.Processing)
        {
            throw AppException.Conflict("The document is already being processed.");
        }

        document.Status = DocumentStatus.Pending;
        document.Error = null;
        await dbContext.SaveChangesAsync(cancellationToken);

        ingestionQueue.Add(document.Id);
        return DocumentVM.FromEntity(document);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var document = await FindAsync(id, cancellationToken);
        if (document.Status == DocumentStatus.Processing)
        {
            throw AppException.Conflict("The document is being processed. Try again in a moment.");
        }

        dbContext.Documents.Remove(document); // its chunks are deleted too (cascade)
        await dbContext.SaveChangesAsync(cancellationToken);

        fileStorage.Delete(document.StoredFileName);
    }

    public async Task<(Stream Content, string FileName, string ContentType)> GetFileAsync(Guid id, CancellationToken cancellationToken)
    {
        // FindAsync applies the access rule: someone from Sales gets "not found" for an HR file,
        // even if they guess its id.
        var document = await FindAsync(id, cancellationToken);

        var contentType = document.FileType switch
        {
            "pdf" => "application/pdf",
            "docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "md" => "text/markdown; charset=utf-8",
            _ => "text/plain; charset=utf-8",
        };

        return (fileStorage.OpenRead(document.StoredFileName), document.FileName, contentType);
    }

    public async Task<int> AddSamplesAsync(CancellationToken cancellationToken)
    {
        var root = Path.Combine(environment.ContentRootPath, configs.SampleFolder);
        if (!Directory.Exists(root))
        {
            throw AppException.NotFound($"The folder {configs.SampleFolder} was not found next to the project.");
        }

        var existing = await dbContext.Documents.Select(d => d.Department + "/" + d.FileName).ToListAsync(cancellationToken);
        var added = 0;

        // SampleDocuments/<Department>/<file>: the folder name decides who may see the file.
        foreach (var departmentFolder in Directory.GetDirectories(root))
        {
            var department = ValidateDepartment(Path.GetFileName(departmentFolder));

            foreach (var path in Directory.GetFiles(departmentFolder))
            {
                var fileName = Path.GetFileName(path);
                var fileType = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
                if (!supportedFileTypes.Contains(fileType) || existing.Contains(department + "/" + fileName))
                {
                    continue;
                }

                await using var content = File.OpenRead(path);
                await AddDocumentAsync(content, fileName, fileType, content.Length, department, cancellationToken);
                added++;
            }
        }

        return added;
    }

    private async Task<Document> AddDocumentAsync(
        Stream content, string fileName, string fileType, long size, string department, CancellationToken cancellationToken)
    {
        var storedFileName = await fileStorage.SaveAsync(content, fileType, cancellationToken);

        var document = new Document
        {
            Id = Guid.NewGuid(),
            FileName = fileName.Length > 255 ? fileName[^255..] : fileName,
            StoredFileName = storedFileName,
            FileType = fileType,
            SizeBytes = size,
            Department = department,
            Status = DocumentStatus.Pending,
            UploadedById = currentUser.Id,
            CreatedAt = DateTime.UtcNow,
        };

        dbContext.Documents.Add(document);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Load the uploader's name for the response.
        await dbContext.Entry(document).Reference(d => d.UploadedBy).LoadAsync(cancellationToken);

        ingestionQueue.Add(document.Id);
        return document;
    }

    /// <summary>Returns the department with the right spelling ("hr" -> "HR"), or throws 400.</summary>
    private static string ValidateDepartment(string department)
    {
        return Departments.DocumentVisibility.FirstOrDefault(d => d.Equals(department?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw AppException.BadRequest($"Department must be one of: {string.Join(", ", Departments.DocumentVisibility)}.");
    }

    private async Task<Document> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.Documents
            .VisibleTo(currentUser)
            .Include(d => d.UploadedBy)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw AppException.NotFound("Document not found.");
    }
}
