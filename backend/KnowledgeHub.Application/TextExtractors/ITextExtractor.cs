using KnowledgeHub.Application.Models;

namespace KnowledgeHub.Application.TextExtractors;

/// <summary>
/// Reads the text out of one kind of file. One class per file type:
/// to support a new type (e.g. .pptx), write a new class and register it — nothing else changes.
/// </summary>
public interface ITextExtractor
{
    /// <summary>The file types this extractor reads, e.g. ["pdf"].</summary>
    IReadOnlyCollection<string> FileTypes { get; }

    List<TextSection> Read(Stream file);
}
