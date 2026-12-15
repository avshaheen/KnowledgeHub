namespace KnowledgeHub.Application.Models;

/// <summary>
/// A piece of text read from a file. PageNumber is the PDF page;
/// null for Word, text and Markdown files, which have no pages.
/// </summary>
public record TextSection(int? PageNumber, string Text);

/// <summary>A small piece of a section, ready to be turned into an embedding.</summary>
public record TextChunk(int? PageNumber, string Text);
