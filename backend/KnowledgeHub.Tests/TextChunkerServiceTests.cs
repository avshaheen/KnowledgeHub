using KnowledgeHub.Application.Configurations;
using KnowledgeHub.Application.Models;
using KnowledgeHub.Application.Services;
using Microsoft.Extensions.Options;

namespace KnowledgeHub.Tests;

public class TextChunkerServiceTests
{
    // Small numbers so the tests are easy to follow: 10 words per chunk, 2 shared with the next chunk.
    private readonly TextChunkerService chunker = new(Options.Create(new DocumentsConfigs
    {
        ChunkSizeWords = 10,
        ChunkOverlapWords = 2,
    }));

    private static string Words(int count, int start = 1) =>
        string.Join(' ', Enumerable.Range(start, count).Select(i => $"w{i}"));

    [Fact]
    public void Split_MakesOverlappingChunks()
    {
        var chunks = chunker.Split([new TextSection(1, Words(25))]);

        // words 1-10, 9-18, 17-25
        Assert.Equal(3, chunks.Count);
        Assert.StartsWith("w1 ", chunks[0].Text);
        Assert.StartsWith("w9 ", chunks[1].Text);
        Assert.StartsWith("w17 ", chunks[2].Text);
        Assert.EndsWith("w25", chunks[2].Text);
    }

    [Fact]
    public void Split_KeepsThePageNumberOfEachSection()
    {
        var chunks = chunker.Split([new TextSection(3, Words(8)), new TextSection(4, Words(8, 100))]);

        Assert.Equal(new int?[] { 3, 4 }, chunks.Select(c => c.PageNumber));
    }

    [Fact]
    public void Split_KeepsNullPageNumbers_ForFilesWithoutPages()
    {
        var chunks = chunker.Split([new TextSection(null, Words(8))]);

        Assert.Null(Assert.Single(chunks).PageNumber);
    }

    [Fact]
    public void Split_SkipsSectionsWithAlmostNoText()
    {
        var chunks = chunker.Split([new TextSection(1, "Page 1"), new TextSection(2, "   ")]);

        Assert.Empty(chunks);
    }
}
