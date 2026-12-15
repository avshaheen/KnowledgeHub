using KnowledgeHub.Application.Exceptions;
using KnowledgeHub.Application.Models;
using KnowledgeHub.Application.TextExtractors;
using KnowledgeHub.DataAccess;
using KnowledgeHub.Domain.Entities;
using KnowledgeHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Pgvector;

namespace KnowledgeHub.Application.Services;

/// <summary>
/// Prepares an uploaded document for chat. This is the "indexing" half of RAG:
///   file → text (the right ITextExtractor for its type) → small chunks → embeddings → PostgreSQL (pgvector)
/// </summary>
public interface IIngestionService
{
    Task ProcessAsync(Guid documentId, CancellationToken cancellationToken);
}

public class IngestionService : IIngestionService
{
    private readonly AppDbContext dbContext;
    private readonly IFileStorageService fileStorage;
    private readonly IEnumerable<ITextExtractor> textExtractors;
    private readonly ITextChunkerService textChunker;
    private readonly IAiService aiService;
    private readonly ILogger<IngestionService> logger;

    public IngestionService(
        AppDbContext dbContext,
        IFileStorageService fileStorage,
        IEnumerable<ITextExtractor> textExtractors,
        ITextChunkerService textChunker,
        IAiService aiService,
        ILogger<IngestionService> logger)
    {
        this.dbContext = dbContext;
        this.fileStorage = fileStorage;
        this.textExtractors = textExtractors;
        this.textChunker = textChunker;
        this.aiService = aiService;
        this.logger = logger;
    }

    public async Task ProcessAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents.FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);
        if (document == null || document.Status == DocumentStatus.Ready)
        {
            return; // deleted meanwhile, or already done
        }

        document.Status = DocumentStatus.Processing;
        document.Error = null;
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            // 1. Read the text with the extractor for this file type
            var extractor = textExtractors.FirstOrDefault(e => e.FileTypes.Contains(document.FileType))
                ?? throw AppException.BadRequest($"No reader for .{document.FileType} files.");

            List<TextSection> sections;
            await using (var file = fileStorage.OpenRead(document.StoredFileName))
            {
                sections = extractor.Read(file);
            }

            // 2. Cut the text into small chunks
            var chunks = textChunker.Split(sections);
            if (chunks.Count == 0)
            {
                throw AppException.BadRequest("No text found in this file. If it is a scanned PDF, it has only images.");
            }

            // 3. Create an embedding for every chunk. The file name goes in front of the text,
            //    so a chunk from "Leave policy.md" also matches questions about leave.
            var embeddings = await aiService.CreateDocumentEmbeddingsAsync(
                chunks.Select(c => $"{document.FileName}\n{c.Text}").ToList(), cancellationToken);

            // 4. Save the chunks (remove old ones first, in case this is a re-process)
            await dbContext.DocumentChunks
                .Where(c => c.DocumentId == document.Id)
                .ExecuteDeleteAsync(cancellationToken);

            for (var i = 0; i < chunks.Count; i++)
            {
                dbContext.DocumentChunks.Add(new DocumentChunk
                {
                    Id = Guid.NewGuid(),
                    DocumentId = document.Id,
                    PageNumber = chunks[i].PageNumber,
                    Content = chunks[i].Text,
                    Embedding = new Vector(embeddings[i]),
                });
            }

            // 5. Mark the document as ready
            document.Status = DocumentStatus.Ready;
            document.ChunkCount = chunks.Count;
            document.ProcessedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Processed {FileName} ({Department}): {Chunks} chunks", document.FileName, document.Department, chunks.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Processing failed for {FileName}", document.FileName);

            // Forget any chunks that were added but not saved, then save the failure.
            foreach (var entry in dbContext.ChangeTracker.Entries<DocumentChunk>().ToList())
            {
                entry.State = EntityState.Detached;
            }

            document.Status = DocumentStatus.Failed;
            document.Error = ex switch
            {
                AppException => ex.Message,
                HttpRequestException => "Could not reach Ollama. Make sure it is running and the models are pulled.",
                _ => "Could not read this file: " + ex.Message,
            };
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }
    }
}
