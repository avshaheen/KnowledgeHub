using KnowledgeHub.Domain.Entities;
using KnowledgeHub.Domain.Enums;

namespace KnowledgeHub.Application.Models.ResponseModels;

public class DocumentVM
{
    public Guid Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FileType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string Department { get; set; } = string.Empty;

    public DocumentStatus Status { get; set; }

    public int ChunkCount { get; set; }

    public string? Error { get; set; }

    public string UploadedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? ProcessedAt { get; set; }

    /// <summary>Needs the UploadedBy navigation loaded (Include).</summary>
    public static DocumentVM FromEntity(Document document) => new()
    {
        Id = document.Id,
        FileName = document.FileName,
        FileType = document.FileType,
        SizeBytes = document.SizeBytes,
        Department = document.Department,
        Status = document.Status,
        ChunkCount = document.ChunkCount,
        Error = document.Error,
        UploadedBy = document.UploadedBy?.FullName ?? string.Empty,
        CreatedAt = document.CreatedAt,
        ProcessedAt = document.ProcessedAt,
    };
}
