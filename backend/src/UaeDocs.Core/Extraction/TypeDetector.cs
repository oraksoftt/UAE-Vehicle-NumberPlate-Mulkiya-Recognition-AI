/*namespace UaeDocs.Core.Extraction;

public static class TypeDetector
{
    public enum Kind { Pdf, Word, Excel, Image, Unknown }

    public static Kind Detect(string fileName, string? mimeType)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".pdf" => Kind.Pdf,
            ".docx" or ".doc" => Kind.Word,
            ".xlsx" or ".xls" => Kind.Excel,
            ".png" or ".jpg" or ".jpeg" or ".bmp" or ".tif" or ".tiff" or ".webp" => Kind.Image,
            _ => Kind.Unknown
        };
    }

    public static string GuessDocType(string fileName, bool fromImage)
    {
        var name = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
        if (name.Contains("plate") || name.Contains("nopl") || name.Contains("vehicle")) return "Plate";
        return fromImage ? "Plate" : "GenericDoc";
    }
}
*/
namespace UaeDocs.Core.Extraction;

public static class TypeDetector
{
    public enum Kind { Pdf, Word, Excel, Image, Unknown }

    public static Kind Detect(string fileName, string? mimeType)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(ext))
        {
            return ext switch
            {
                ".pdf" => Kind.Pdf,
                ".docx" or ".doc" => Kind.Word,
                ".xlsx" or ".xls" => Kind.Excel,
                ".png" or ".jpg" or ".jpeg" or ".bmp" or ".tif" or ".tiff" or ".webp" => Kind.Image,
                _ => Kind.Unknown
            };
        }

        // Fallback to MIME type if filename has no extension
        return (mimeType?.ToLowerInvariant()) switch
        {
            "application/pdf" => Kind.Pdf,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" or "application/msword" => Kind.Word,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" or "application/vnd.ms-excel" => Kind.Excel,
            string m when m.StartsWith("image/") => Kind.Image,
            _ => Kind.Unknown
        };
    }

    public static string GuessDocType(string fileName, bool fromImage)
    {
        var name = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();

        if (name.Contains("mulkiya") || name.Contains("mulkiah") || name.Contains("license")
            || name.Contains("licence") || name.Contains("registration") || name.Contains("rta")
            || name.Contains("veh_card") || name.Contains("vehicle_card"))
        {
            return "Mulkiya";
        }

        if (name.Contains("plate") || name.Contains("nopl") || name.Contains("numberplate"))
        {
            return "Plate";
        }

        // Default images to Plate (DocumentPipeline will auto-upgrade to Mulkiya if OCR sees Mulkiya text)
        return fromImage ? "Plate" : "GenericDoc";
    }
}
