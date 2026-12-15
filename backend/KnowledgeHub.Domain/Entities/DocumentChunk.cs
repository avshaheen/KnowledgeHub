using Pgvector;

namespace KnowledgeHub.Domain.Entities;

/// <summary>A small piece of a document's text + its embedding (768 numbers that describe its meaning).</summary>
public class DocumentChunk
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }

    public Document Document { get; set; } = null!;

    /// <summary>The PDF page the text is on. Null for Word, text and Markdown files (they have no pages).</summary>
    public int? PageNumber { get; set; }

    public string Content { get; set; } = string.Empty;

    public Vector Embedding { get; set; } = null!;
}
