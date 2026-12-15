using System.IO.Compression;
using System.Text;
using KnowledgeHub.Application.TextExtractors;

namespace KnowledgeHub.Tests;

public class TextExtractorTests
{
    [Fact]
    public void PlainText_ReturnsTheWholeFile_WithoutPageNumber()
    {
        using var file = new MemoryStream(Encoding.UTF8.GetBytes("# Leave policy\nYou get 25 days."));

        var section = Assert.Single(new PlainTextExtractor().Read(file));

        Assert.Null(section.PageNumber);
        Assert.Contains("You get 25 days.", section.Text);
    }

    [Fact]
    public void Docx_ReadsTheParagraphs()
    {
        using var file = MakeDocx(
            """<w:p><w:r><w:t>IT Security Policy</w:t></w:r></w:p>""",
            """<w:p><w:r><w:t xml:space="preserve">Use </w:t></w:r><w:r><w:t>MFA</w:t></w:r><w:r><w:tab/><w:t>always.</w:t></w:r></w:p>""");

        var text = Assert.Single(new DocxTextExtractor().Read(file)).Text;

        Assert.Contains("IT Security Policy", text);
        Assert.Contains("Use MFA always.", text);
    }

    [Fact]
    public void Docx_Throws_WhenTheZipIsNotAWordDocument()
    {
        using var file = new MemoryStream();
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
        {
            zip.CreateEntry("something-else.txt");
        }

        file.Position = 0;

        Assert.Throws<InvalidDataException>(() => new DocxTextExtractor().Read(file));
    }

    [Theory]
    [InlineData("pdf", typeof(PdfTextExtractor))]
    [InlineData("docx", typeof(DocxTextExtractor))]
    [InlineData("txt", typeof(PlainTextExtractor))]
    [InlineData("md", typeof(PlainTextExtractor))]
    public void EachFileType_HasAnExtractor(string fileType, Type expected)
    {
        ITextExtractor[] extractors = [new PdfTextExtractor(), new DocxTextExtractor(), new PlainTextExtractor()];

        Assert.IsType(expected, extractors.Single(e => e.FileTypes.Contains(fileType)));
    }

    /// <summary>A .docx is a ZIP with the text in word/document.xml: build the smallest one possible.</summary>
    private static MemoryStream MakeDocx(params string[] paragraphs)
    {
        var xml =
            """<?xml version="1.0" encoding="UTF-8"?>""" +
            """<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>""" +
            string.Concat(paragraphs) +
            "</w:body></w:document>";

        var file = new MemoryStream();
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
        using (var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open()))
        {
            writer.Write(xml);
        }

        file.Position = 0;
        return file;
    }
}
