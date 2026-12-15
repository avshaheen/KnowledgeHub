using KnowledgeHub.Application.Exceptions;
using KnowledgeHub.Application.Models.ResponseModels;
using KnowledgeHub.DataAccess;
using KnowledgeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.Application.Services;

/// <summary>The current user's chats. Nobody can open, rename or delete another user's chat.</summary>
public interface IConversationService
{
    Task<List<ConversationVM>> GetAllAsync(CancellationToken cancellationToken);

    Task<ConversationDetailVM> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<ConversationVM> CreateAsync(CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}

public class ConversationService : IConversationService
{
    private readonly AppDbContext dbContext;
    private readonly ICurrentUser currentUser;

    public ConversationService(AppDbContext dbContext, ICurrentUser currentUser)
    {
        this.dbContext = dbContext;
        this.currentUser = currentUser;
    }

    public async Task<List<ConversationVM>> GetAllAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;

        return await dbContext.Conversations
            .Where(c => c.UserId == userId) // only MY chats
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new ConversationVM
            {
                Id = c.Id,
                Title = c.Title,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ConversationDetailVM> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;

        // "Not found" (not "forbidden") for someone else's chat: we don't even admit it exists.
        var conversation = await dbContext.Conversations
            .AsNoTracking()
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, cancellationToken)
            ?? throw AppException.NotFound("Conversation not found.");

        return ConversationDetailVM.FromEntityWithMessages(conversation);
    }

    public async Task<ConversationVM> CreateAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = currentUser.Id,
            CreatedAt = now,
            UpdatedAt = now,
        };

        dbContext.Conversations.Add(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ConversationVM.FromEntity(conversation);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var deleted = await dbContext.Conversations
            .Where(c => c.Id == id && c.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        if (deleted == 0)
        {
            throw AppException.NotFound("Conversation not found.");
        }
    }
}
