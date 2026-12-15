using KnowledgeHub.Application.Models;

namespace KnowledgeHub.Application.TextExtractors;

/// <summary>Plain text and Markdown: the file already is text.</summary>
public class PlainTextExtractor : ITextExtractor
{
    public IReadOnlyCollection<string> FileTypes { get; } = ["txt", "md"];

    public List<TextSection> Read(Stream file)
    {
        using var reader = new StreamReader(file); // detects UTF-8 / UTF-16 automatically
        return [new TextSection(null, reader.ReadToEnd())];
    }
}
