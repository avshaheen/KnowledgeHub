using KnowledgeHub.Application.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace KnowledgeHub.Application.TextExtractors;

/// <summary>PDF files, read with the PdfPig library. One section per page, so answers can cite the page.</summary>
public class PdfTextExtractor : ITextExtractor
{
    public IReadOnlyCollection<string> FileTypes { get; } = ["pdf"];

    public List<TextSection> Read(Stream file)
    {
        using var document = PdfDocument.Open(file);

        return document.GetPages()
            .Select(page => new TextSection(page.Number, ContentOrderTextExtractor.GetText(page)))
            .ToList();
    }
}
