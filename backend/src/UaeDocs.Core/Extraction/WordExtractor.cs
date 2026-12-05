using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace UaeDocs.Core.Extraction;

public static class WordExtractor
{
    public static string Extract(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var doc = WordprocessingDocument.Open(stream, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body is null) return "";
        return string.Join("\n", body.Descendants<Paragraph>().Select(p => p.InnerText));
    }
}
