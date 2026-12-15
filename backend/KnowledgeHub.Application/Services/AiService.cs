using KnowledgeHub.Application.Configurations;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OllamaSharp;

namespace KnowledgeHub.Application.Services;

/// <summary>
/// Everything that talks to the AI models.
/// The rest of the app only knows this interface, so you could switch from Ollama
/// to OpenAI by writing another class that implements it (Dependency Inversion).
/// </summary>
public interface IAiService
{
    /// <summary>Turns document chunks into embeddings (one per chunk, same order).</summary>
    Task<List<float[]>> CreateDocumentEmbeddingsAsync(List<string> texts, CancellationToken cancellationToken);

    /// <summary>Turns a question into an embedding, so it can be compared with the chunks.</summary>
    Task<float[]> CreateQuestionEmbeddingAsync(string question, CancellationToken cancellationToken);

    /// <summary>Sends instructions + a prompt to the chat model and returns its answer.</summary>
    Task<string> AskAsync(string instructions, string prompt, CancellationToken cancellationToken);

    /// <summary>Checks that Ollama is running.</summary>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken);
}

/// <summary>IAiService implemented with Ollama running on this computer.</summary>
public class OllamaAiService : IAiService
{
    private const int EmbeddingBatchSize = 16;

    private readonly OllamaConfigs configs;
    private readonly IHttpClientFactory httpClientFactory;
    private readonly IChatClient chatClient;
    private readonly IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator;

    public OllamaAiService(IHttpClientFactory httpClientFactory, IOptions<OllamaConfigs> options)
    {
        this.httpClientFactory = httpClientFactory;
        configs = options.Value;

        // OllamaApiClient implements the standard .NET AI interfaces (IChatClient, IEmbeddingGenerator).
        chatClient = new OllamaApiClient(httpClientFactory.CreateClient(OllamaConfigs.HttpClientName), configs.ChatModel);
        embeddingGenerator = new OllamaApiClient(httpClientFactory.CreateClient(OllamaConfigs.HttpClientName), configs.EmbeddingModel);
    }

    public async Task<List<float[]>> CreateDocumentEmbeddingsAsync(List<string> texts, CancellationToken cancellationToken)
    {
        var result = new List<float[]>();

        // Send the texts in small batches so Ollama isn't overloaded.
        foreach (var batch in texts.Chunk(EmbeddingBatchSize))
        {
            var inputs = batch.Select(text => configs.DocumentPrefix + text);
            var embeddings = await embeddingGenerator.GenerateAsync(inputs, cancellationToken: cancellationToken);
            result.AddRange(embeddings.Select(e => e.Vector.ToArray()));
        }

        return result;
    }

    public async Task<float[]> CreateQuestionEmbeddingAsync(string question, CancellationToken cancellationToken)
    {
        var vector = await embeddingGenerator.GenerateVectorAsync(configs.QueryPrefix + question, cancellationToken: cancellationToken);
        return vector.ToArray();
    }

    public async Task<string> AskAsync(string instructions, string prompt, CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, instructions),
            new(ChatRole.User, prompt),
        };

        var response = await chatClient.GetResponseAsync(messages, new ChatOptions { Temperature = 0.2f }, cancellationToken);
        return response.Text.Trim();
    }

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken)
    {
        try
        {
            var http = httpClientFactory.CreateClient(OllamaConfigs.HttpClientName);
            using var response = await http.GetAsync("api/tags", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }
}
