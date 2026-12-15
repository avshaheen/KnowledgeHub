using KnowledgeHub.Domain.Entities;
using KnowledgeHub.Domain.Enums;

namespace KnowledgeHub.Application.Models.ResponseModels;

public class MessageVM
{
    public Guid Id { get; set; }

    public MessageRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    public List<CitationVM> Citations { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public static MessageVM FromEntity(Message message) => new()
    {
        Id = message.Id,
        Role = message.Role,
        Content = message.Content,
        Citations = message.Sources.Select(s => new CitationVM
        {
            Number = s.Number,
            DocumentId = s.DocumentId,
            FileName = s.FileName,
            PageNumber = s.PageNumber,
            Snippet = s.Snippet,
        }).ToList(),
        CreatedAt = message.CreatedAt,
    };
}

/// <summary>A source of an answer. The answer text refers to it as [Number].</summary>
public class CitationVM
{
    public int Number { get; set; }

    public Guid DocumentId { get; set; }

    public string FileName { get; set; } = string.Empty;

    /// <summary>Only for PDFs.</summary>
    public int? PageNumber { get; set; }

    public string Snippet { get; set; } = string.Empty;
}
