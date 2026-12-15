using KnowledgeHub.Domain.Entities;

namespace KnowledgeHub.Application.Models.ResponseModels;

/// <summary>A chat in the sidebar list (no messages).</summary>
public class ConversationVM
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public static ConversationVM FromEntity(Conversation conversation) => new()
    {
        Id = conversation.Id,
        Title = conversation.Title,
        CreatedAt = conversation.CreatedAt,
        UpdatedAt = conversation.UpdatedAt,
    };
}

/// <summary>One chat with all its messages.</summary>
public class ConversationDetailVM : ConversationVM
{
    public List<MessageVM> Messages { get; set; } = [];

    public static ConversationDetailVM FromEntityWithMessages(Conversation conversation) => new()
    {
        Id = conversation.Id,
        Title = conversation.Title,
        CreatedAt = conversation.CreatedAt,
        UpdatedAt = conversation.UpdatedAt,
        Messages = conversation.Messages.OrderBy(m => m.CreatedAt).Select(MessageVM.FromEntity).ToList(),
    };
}
