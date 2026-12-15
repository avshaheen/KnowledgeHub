using KnowledgeHub.Domain.Enums;

namespace KnowledgeHub.Domain.Entities;

/// <summary>An uploaded company document (PDF, Word, text or Markdown).</summary>
public class Document
{
    public Guid Id { get; set; }

    /// <summary>The original file name, e.g. "Leave policy.pdf".</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>The random name it is stored under in the uploads folder.</summary>
    public string StoredFileName { get; set; } = string.Empty;

    /// <summary>"pdf", "docx", "txt" or "md".</summary>
    public string FileType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    /// <summary>Who may see it: Departments.Everyone or one department, e.g. "HR".</summary>
    public string Department { get; set; } = string.Empty;

    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;

    public int ChunkCount { get; set; }

    /// <summary>Why processing failed (only when Status = Failed).</summary>
    public string? Error { get; set; }

    public Guid UploadedById { get; set; }

    public User UploadedBy { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? ProcessedAt { get; set; }

    public List<DocumentChunk> Chunks { get; set; } = [];
}
