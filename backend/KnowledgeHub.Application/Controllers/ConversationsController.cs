using KnowledgeHub.Application.Models.RequestModels;
using KnowledgeHub.Application.Models.ResponseModels;
using KnowledgeHub.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeHub.Application.Controllers;

/// <summary>The current user's chats. (Login is required by the fallback policy in AddAuth.)</summary>
[Route("api/[controller]")]
[ApiController]
public class ConversationsController : ControllerBase
{
    private readonly IConversationService conversationService;
    private readonly IChatService chatService;

    public ConversationsController(IConversationService conversationService, IChatService chatService)
    {
        this.conversationService = conversationService;
        this.chatService = chatService;
    }

    // GET api/conversations
    [HttpGet]
    public Task<List<ConversationVM>> GetAll(CancellationToken cancellationToken)
        => conversationService.GetAllAsync(cancellationToken);

    // GET api/conversations/{id}
    [HttpGet("{id:guid}")]
    public Task<ConversationDetailVM> GetById(Guid id, CancellationToken cancellationToken)
        => conversationService.GetByIdAsync(id, cancellationToken);

    // POST api/conversations
    [HttpPost]
    public Task<ConversationVM> Create(CancellationToken cancellationToken)
        => conversationService.CreateAsync(cancellationToken);

    // DELETE api/conversations/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await conversationService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    // POST api/conversations/{id}/messages   { "content": "How many leave days do I get?" }
    [HttpPost("{id:guid}/messages")]
    public Task<AskQuestionResultVM> Ask(Guid id, AskQuestionVM model, CancellationToken cancellationToken)
        => chatService.AskAsync(id, model, cancellationToken);
}
