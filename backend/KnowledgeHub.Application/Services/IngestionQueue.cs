using System.Threading.Channels;

namespace KnowledgeHub.Application.Services;

/// <summary>
/// A simple in-memory queue of document ids waiting to be processed.
/// DocumentService adds to it; IngestionWorker (a background service) reads from it.
/// Registered as a singleton, so both share the same queue.
/// </summary>
public class IngestionQueue
{
    private readonly Channel<Guid> channel = Channel.CreateUnbounded<Guid>();

    public void Add(Guid documentId) => channel.Writer.TryWrite(documentId);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken) =>
        channel.Reader.ReadAllAsync(cancellationToken);
}
