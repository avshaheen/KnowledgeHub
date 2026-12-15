using KnowledgeHub.Domain.Enums;

namespace KnowledgeHub.Domain.Entities;

/// <summary>One message in a chat: a question from the user or an answer from the AI.</summary>
public class Message
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public Conversation Conversation { get; set; } = null!;

    public MessageRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    /// <summary>The document passages the answer is based on (saved as JSON).</summary>
    public List<MessageSource> Sources { get; set; } = [];

    public DateTime CreatedAt { get; set; }
}

/// <summary>A passage used in an answer. The answer refers to it as [Number].</summary>
public class MessageSource
{
    public int Number { get; set; }

    public Guid DocumentId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public int? PageNumber { get; set; }

    public string Snippet { get; set; } = string.Empty;
}
