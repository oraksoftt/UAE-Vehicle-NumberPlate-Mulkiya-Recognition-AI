using System.Text;
using UglyToad.PdfPig;

namespace UaeDocs.Core.Extraction;

public static class PdfTextExtractor
{
    public static (string text, bool hasTextLayer) Extract(byte[] pdfBytes)
    {
        using var stream = new MemoryStream(pdfBytes);
        using var pdf = PdfDocument.Open(stream);
        var sb = new StringBuilder();
        foreach (var page in pdf.GetPages())
            sb.AppendLine(page.Text);
        var text = sb.ToString().Trim();
        return (text, text.Length > 40);
    }
}
