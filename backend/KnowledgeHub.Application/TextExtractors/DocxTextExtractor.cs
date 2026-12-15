using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using KnowledgeHub.Application.Models;

namespace KnowledgeHub.Application.TextExtractors;

/// <summary>
/// Word (.docx) files, without any extra library: a .docx is a ZIP file, and the text
/// is in "word/document.xml" as &lt;w:p&gt; (paragraph) elements holding &lt;w:t&gt; (text) elements.
/// </summary>
public class DocxTextExtractor : ITextExtractor
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    public IReadOnlyCollection<string> FileTypes { get; } = ["docx"];

    public List<TextSection> Read(Stream file)
    {
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        var entry = zip.GetEntry("word/document.xml")
            ?? throw new InvalidDataException("This is not a valid Word document.");

        XDocument xml;
        using (var stream = entry.Open())
        {
            xml = XDocument.Load(stream);
        }

        var text = new StringBuilder();
        foreach (var paragraph in xml.Descendants(W + "p"))
        {
            foreach (var element in paragraph.Descendants())
            {
                if (element.Name == W + "t")
                {
                    text.Append(element.Value);
                }
                else if (element.Name == W + "tab")
                {
                    text.Append(' ');
                }
                else if (element.Name == W + "br")
                {
                    text.AppendLine();
                }
            }

            text.AppendLine();
        }

        // Word documents have no fixed pages (they depend on the printer), so: one section, no page number.
        return [new TextSection(null, text.ToString())];
    }
}
