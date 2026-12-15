using KnowledgeHub.Application.Configurations;
using KnowledgeHub.Application.Exceptions;
using Microsoft.Extensions.Options;

namespace KnowledgeHub.Application.Services;

/// <summary>Saves, opens and deletes the uploaded files.</summary>
public interface IFileStorageService
{
    /// <summary>Saves the content and returns the name it was stored under.</summary>
    Task<string> SaveAsync(Stream content, string fileType, CancellationToken cancellationToken);

    Stream OpenRead(string storedFileName);

    void Delete(string storedFileName);
}

/// <summary>Stores files in a folder on this computer (Documents:UploadFolder in appsettings.json).</summary>
public class FileStorageService : IFileStorageService
{
    private readonly string folder;

    public FileStorageService(IOptions<DocumentsConfigs> options, IWebHostEnvironment environment)
    {
        folder = Path.Combine(environment.ContentRootPath, options.Value.UploadFolder);
        Directory.CreateDirectory(folder);
    }

    public async Task<string> SaveAsync(Stream content, string fileType, CancellationToken cancellationToken)
    {
        // A new random name, so two uploads called "policy.pdf" never overwrite each other,
        // and a file name chosen by the user never decides where we write.
        var storedFileName = $"{Guid.NewGuid():N}.{fileType}";

        await using var stream = File.Create(Path.Combine(folder, storedFileName));
        await content.CopyToAsync(stream, cancellationToken);

        return storedFileName;
    }

    public Stream OpenRead(string storedFileName)
    {
        var path = GetPath(storedFileName);
        if (!File.Exists(path))
        {
            throw AppException.NotFound("The file is missing from the uploads folder.");
        }

        return File.OpenRead(path);
    }

    public void Delete(string storedFileName)
    {
        var path = GetPath(storedFileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    // Path.GetFileName stops names like "..\..\secret.txt" from leaving the folder.
    private string GetPath(string storedFileName) => Path.Combine(folder, Path.GetFileName(storedFileName));
}
