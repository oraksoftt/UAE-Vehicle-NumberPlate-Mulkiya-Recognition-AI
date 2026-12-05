using System.Diagnostics;

namespace UaeDocs.Core.Extraction;

public static class TesseractCliExtractor
{
    public static string? TryExtract(byte[] imageBytes, string ext = ".png")
    {
        try
        {
            var tmpImg = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{ext}");
            var outBase = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            File.WriteAllBytes(tmpImg, imageBytes);
            var psi = new ProcessStartInfo("tesseract", $"\"{tmpImg}\" \"{outBase}\" -l eng+ara")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p is null) return null;
            if (!p.WaitForExit(30000)) { try { p.Kill(); } catch { } return null; }
            var outTxt = outBase + ".txt";
            if (!File.Exists(outTxt)) return null;
            var text = File.ReadAllText(outTxt);
            try { File.Delete(outTxt); File.Delete(tmpImg); } catch { }
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch { return null; }
    }
}
