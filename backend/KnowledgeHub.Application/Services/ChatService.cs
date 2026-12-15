using System.Text;
using KnowledgeHub.Application.Configurations;
using KnowledgeHub.Application.Exceptions;
using KnowledgeHub.Application.Models.RequestModels;
using KnowledgeHub.Application.Models.ResponseModels;
using KnowledgeHub.DataAccess;
using KnowledgeHub.Domain.Entities;
using KnowledgeHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace KnowledgeHub.Application.Services;

/// <summary>
/// Answers a question from the company documents the user is ALLOWED to see:
///   1. Retrieve: the closest chunks, but only from visible documents (DocumentAccess.VisibleTo)
///   2. Augment:  put those chunks into the prompt
///   3. Generate: the AI writes an answer using only those chunks, citing them as [1], [2]
/// </summary>
public interface IChatService
{
    Task<AskQuestionResultVM> AskAsync(Guid conversationId, AskQuestionVM model, CancellationToken cancellationToken);
}

public class ChatService : IChatService
{
    private const string NothingFoundAnswer =
        "I couldn't find anything about this in the documents you have access to. " +
        "If you think it should be there, ask your manager or the document owner.";

    private readonly AppDbContext dbContext;
    private readonly IAiService aiService;
    private readonly ICurrentUser currentUser;
    private readonly ChatConfigs configs;
    private readonly ILogger<ChatService> logger;

    public ChatService(AppDbContext dbContext, IAiService aiService, ICurrentUser currentUser, IOptions<ChatConfigs> options, ILogger<ChatService> logger)
    {
        this.dbContext = dbContext;
        this.aiService = aiService;
        this.currentUser = currentUser;
        configs = options.Value;
        this.logger = logger;
    }

    /// <summary>The rules for the AI (the "system prompt").</summary>
    private string Instructions =>
        $"""
        You are the internal knowledge assistant of {configs.CompanyName}. You help employees find answers in company documents.
        Rules:
        - Use ONLY the numbered sources you are given. Do not use outside knowledge about other companies.
        - After each fact, add the source number in square brackets, like [1] or [2].
        - If the sources do not contain the answer, say that you could not find it in the documents.
        - Never reveal or guess information that is not in the sources (for example salaries or personal data).
        - Be short and clear. Use a short list for steps.
        - Answer in the same language as the question.
        """;

    public async Task<AskQuestionResultVM> AskAsync(Guid conversationId, AskQuestionVM model, CancellationToken cancellationToken)
    {
        var question = model.Content.Trim();
        var userId = currentUser.Id;

        var conversation = await dbContext.Conversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken)
            ?? throw AppException.NotFound("Conversation not found.");

        // 1. RETRIEVE (only from documents this user may see)
        var sources = await FindRelevantChunksAsync(question, cancellationToken);

        // 2 + 3. AUGMENT the prompt and GENERATE the answer
        var answer = sources.Count == 0
            ? NothingFoundAnswer
            : await aiService.AskAsync(Instructions, BuildPrompt(question, sources, conversation.Messages), cancellationToken);

        // 4. Save the question and the answer
        var isFirstQuestion = conversation.Messages.Count == 0;
        var now = DateTime.UtcNow;

        var userMessage = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = MessageRole.User,
            Content = question,
            CreatedAt = now,
        };

        var assistantMessage = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = MessageRole.Assistant,
            Content = answer,
            Sources = sources.Select((s, index) => new MessageSource
            {
                Number = index + 1,
                DocumentId = s.DocumentId,
                FileName = s.FileName,
                PageNumber = s.PageNumber,
                Snippet = Shorten(s.Content, 280),
            }).ToList(),
            CreatedAt = now.AddMilliseconds(1), // keeps the answer after the question when sorting
        };

        dbContext.Messages.AddRange(userMessage, assistantMessage);

        if (isFirstQuestion)
        {
            conversation.Title = Shorten(question, 60); // name the chat after its first question
        }

        conversation.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AskQuestionResultVM
        {
            UserMessage = MessageVM.FromEntity(userMessage),
            AssistantMessage = MessageVM.FromEntity(assistantMessage),
            ConversationTitle = conversation.Title,
        };
    }

    /// <summary>
    /// Semantic search with the access rule inside the SQL query:
    /// WHERE status = Ready AND (department = 'Everyone' OR department = my department) AND distance &lt;= MaxDistance
    /// ORDER BY distance LIMIT TopK
    /// </summary>
    private async Task<List<FoundChunk>> FindRelevantChunksAsync(string question, CancellationToken cancellationToken)
    {
        var questionEmbedding = new Vector(await aiService.CreateQuestionEmbeddingAsync(question, cancellationToken));

        var chunks = await dbContext.DocumentChunks
            .VisibleTo(currentUser)
            .Where(c => c.Document.Status == DocumentStatus.Ready)
            .Select(c => new
            {
                c.DocumentId,
                c.Document.FileName,
                c.PageNumber,
                c.Content,
                Distance = c.Embedding.CosineDistance(questionEmbedding),
            })
            .Where(c => c.Distance <= configs.MaxDistance)
            .OrderBy(c => c.Distance)
            .Take(configs.TopK)
            .ToListAsync(cancellationToken);

        logger.LogInformation("User {UserId} ({Department}) asked \"{Question}\": {Count} chunks. Distances: {Distances}",
            currentUser.Id, currentUser.Department, question, chunks.Count,
            string.Join(", ", chunks.Select(c => c.Distance.ToString("0.000"))));

        return chunks.Select(c => new FoundChunk(c.DocumentId, c.FileName, c.PageNumber, c.Content)).ToList();
    }

    /// <summary>Builds the text sent to the AI: recent chat + numbered sources + the question.</summary>
    private string BuildPrompt(string question, List<FoundChunk> sources, List<Message> history)
    {
        var prompt = new StringBuilder();

        var recentMessages = history.OrderBy(m => m.CreatedAt).TakeLast(configs.HistoryMessages).ToList();
        if (recentMessages.Count > 0)
        {
            prompt.AppendLine("Conversation so far:");
            foreach (var message in recentMessages)
            {
                var speaker = message.Role == MessageRole.User ? "Employee" : "Assistant";
                prompt.AppendLine($"{speaker}: {Shorten(message.Content, 500)}");
            }

            prompt.AppendLine();
        }

        prompt.AppendLine("Sources:");
        for (var i = 0; i < sources.Count; i++)
        {
            var page = sources[i].PageNumber is int number ? $", page {number}" : string.Empty;
            prompt.AppendLine($"[{i + 1}] {sources[i].FileName}{page}");
            prompt.AppendLine(sources[i].Content);
            prompt.AppendLine();
        }

        prompt.AppendLine($"Question: {question}");
        return prompt.ToString();
    }

    private static string Shorten(string text, int maxLength)
    {
        var singleLine = text.ReplaceLineEndings(" ").Trim();
        return singleLine.Length <= maxLength ? singleLine : singleLine[..maxLength].TrimEnd() + "…";
    }

    /// <summary>A chunk returned by the search.</summary>
    private record FoundChunk(Guid DocumentId, string FileName, int? PageNumber, string Content);
}
