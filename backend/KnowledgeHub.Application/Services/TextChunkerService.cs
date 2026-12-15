using KnowledgeHub.Application.Configurations;
using KnowledgeHub.Application.Models;
using Microsoft.Extensions.Options;

namespace KnowledgeHub.Application.Services;

/// <summary>Splits text into small overlapping chunks.</summary>
public interface ITextChunkerService
{
    List<TextChunk> Split(List<TextSection> sections);
}

/// <summary>
/// Example with ChunkSizeWords = 200 and ChunkOverlapWords = 40:
///   chunk 1 = words 0..199, chunk 2 = words 160..359, chunk 3 = words 320..519 ...
/// The overlap keeps a sentence that falls on a border inside at least one chunk.
/// Chunks never mix two PDF pages, so every chunk has one exact page number.
/// </summary>
public class TextChunkerService : ITextChunkerService
{
    private const int MinimumWords = 5;

    private readonly DocumentsConfigs configs;

    public TextChunkerService(IOptions<DocumentsConfigs> options)
    {
        configs = options.Value;
    }

    public List<TextChunk> Split(List<TextSection> sections)
    {
        var chunks = new List<TextChunk>();
        var size = configs.ChunkSizeWords;
        var step = size - configs.ChunkOverlapWords;

        foreach (var section in sections)
        {
            // Splitting on null = split on any whitespace (spaces, new lines, tabs).
            var words = section.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

            for (var start = 0; start < words.Length; start += step)
            {
                var chunkWords = words.Skip(start).Take(size).ToArray();
                if (chunkWords.Length >= MinimumWords)
                {
                    chunks.Add(new TextChunk(section.PageNumber, string.Join(' ', chunkWords)));
                }

                if (start + size >= words.Length)
                {
                    break; // This chunk reached the end of the section.
                }
            }
        }

        return chunks;
    }
}
