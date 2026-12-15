using System.ComponentModel.DataAnnotations;

namespace KnowledgeHub.Application.Configurations;

/// <summary>Settings from the "Ollama" section of appsettings.json.</summary>
public class OllamaConfigs
{
    public const string SectionName = "Ollama";
    public const string HttpClientName = "ollama";

    [Required]
    public string BaseUrl { get; set; } = "http://localhost:11434";

    /// <summary>The model that writes answers.</summary>
    [Required]
    public string ChatModel { get; set; } = "llama3.2";

    /// <summary>The model that turns text into embeddings (768 numbers).</summary>
    [Required]
    public string EmbeddingModel { get; set; } = "nomic-embed-text";

    [Range(10, 3600)]
    public int TimeoutSeconds { get; set; } = 300;

    /// <summary>nomic-embed-text works best when document text starts with this prefix...</summary>
    public string DocumentPrefix { get; set; } = "search_document: ";

    /// <summary>...and questions start with this one.</summary>
    public string QueryPrefix { get; set; } = "search_query: ";
}
