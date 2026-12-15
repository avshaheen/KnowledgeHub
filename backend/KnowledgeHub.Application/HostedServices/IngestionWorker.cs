using KnowledgeHub.Application.Services;
using KnowledgeHub.DataAccess;
using KnowledgeHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.Application.HostedServices;

/// <summary>
/// Runs in the background for as long as the API runs.
/// Takes document ids from the IngestionQueue and processes them one by one,
/// so uploading returns immediately instead of waiting for the AI.
/// </summary>
public class IngestionWorker : BackgroundService
{
    private readonly IngestionQueue ingestionQueue;
    private readonly IServiceScopeFactory scopeFactory;
    private readonly ILogger<IngestionWorker> logger;

    public IngestionWorker(IngestionQueue ingestionQueue, IServiceScopeFactory scopeFactory, ILogger<IngestionWorker> logger)
    {
        this.ingestionQueue = ingestionQueue;
        this.scopeFactory = scopeFactory;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield(); // let the API finish starting first
        await QueueUnfinishedDocumentsAsync(stoppingToken);

        await foreach (var documentId in ingestionQueue.ReadAllAsync(stoppingToken))
        {
            try
            {
                // Services like AppDbContext are "scoped", so we create a scope for each document.
                using var scope = scopeFactory.CreateScope();
                var ingestionService = scope.ServiceProvider.GetRequiredService<IIngestionService>();
                await ingestionService.ProcessAsync(documentId, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Unexpected error while processing document {DocumentId}", documentId);
            }
        }
    }

    /// <summary>After a restart, process documents that were still Pending or Processing.</summary>
    private async Task QueueUnfinishedDocumentsAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var ids = await dbContext.Documents
                .Where(d => d.Status == DocumentStatus.Pending || d.Status == DocumentStatus.Processing)
                .Select(d => d.Id)
                .ToListAsync(stoppingToken);

            foreach (var id in ids)
            {
                ingestionQueue.Add(id);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Could not load unfinished documents");
        }
    }
}
