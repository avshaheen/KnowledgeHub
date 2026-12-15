using System.ComponentModel.DataAnnotations;

namespace KnowledgeHub.Application.Configurations;

/// <summary>Settings from the "Chat" section of appsettings.json.</summary>
public class ChatConfigs
{
    public const string SectionName = "Chat";

    [Required]
    public string CompanyName { get; set; } = "Northstar Tech";

    /// <summary>How many chunks are given to the AI for each question.</summary>
    [Range(1, 20)]
    public int TopK { get; set; } = 5;

    /// <summary>Chunks further away than this (cosine distance: 0 = same meaning, 1 = unrelated) are ignored.</summary>
    [Range(0.05, 1.0)]
    public double MaxDistance { get; set; } = 0.6;

    /// <summary>How many earlier messages are sent with the question, so follow-ups make sense.</summary>
    [Range(0, 20)]
    public int HistoryMessages { get; set; } = 4;
}
