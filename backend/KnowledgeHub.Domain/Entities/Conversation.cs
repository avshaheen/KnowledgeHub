namespace KnowledgeHub.Domain.Entities;

/// <summary>A chat. Every chat belongs to one user, and only that user can open it.</summary>
public class Conversation
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public string Title { get; set; } = "New chat";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<Message> Messages { get; set; } = [];
}
