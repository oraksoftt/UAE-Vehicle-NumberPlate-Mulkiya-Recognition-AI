using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using UaeDocs.Core.Contracts;
using UaeDocs.Core.Extraction;
using UaeDocs.Core.Interfaces;
using UaeDocs.Core.Prompts;
using UaeDocs.Core.Validation;

namespace UaeDocs.Core.Pipeline;

public class DocumentPipeline
{
    private readonly ILlmProvider _llm;
    private readonly ILogger<DocumentPipeline> _log;
    private static readonly SemaphoreSlim _ollamaGate = new(1, 1);

    public DocumentPipeline(ILlmProvider llm, ILogger<DocumentPipeline> log)
    {
        _llm = llm;
        _log = log;
    }

    public async Task<ExtractionResult> ProcessAsync(string fileName, string mimeType, byte[] bytes, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var result = new ExtractionResult { FileName = fileName, Provider = _llm.Name };
        var kind = TypeDetector.Detect(fileName, mimeType);
        var docType = TypeDetector.GuessDocType(fileName, kind == TypeDetector.Kind.Image);
        result.DocType = docType;

        try
        {
            if (kind == TypeDetector.Kind.Image)
            {
                // Run fast Tesseract OCR to extract text hints (and auto-detect Mulkiya vs Plate if needed)
                var tessText = TesseractCliExtractor.TryExtract(bytes, MapExt(fileName));
                result.RawText = string.IsNullOrWhiteSpace(tessText) ? "[ocr-empty]" : tessText;

                // Auto-upgrade docType to "Mulkiya" if OCR text contains Mulkiya keywords
                if (IsMulkiyaText(tessText))
                {
                    docType = "Mulkiya";
                    result.DocType = docType;
                }

                // CRITICAL FIX: For Plates (needs background color!) and Mulkiyas (complex bilingual layout),
                // ALWAYS use Vision LLM on images, passing Tesseract text as an extra hint if available.
                if (docType is "Plate" or "Mulkiya")
                {
                    _log.LogInformation("Image detected as {DocType} — running Vision LLM (with OCR hint: {HasOcr})",docType, !string.IsNullOrWhiteSpace(tessText));
                    await RunVisionAsync(bytes, docType, tessText, result, ct);
                }
                else if (!string.IsNullOrWhiteSpace(tessText) && tessText.Length >= 25)
                {
                    _log.LogInformation("Generic image OCR succeeded ({Len} chars) — using text pipeline", tessText.Length);
                    await RunTextAsync(tessText, docType, result, ct);
                }
                else
                {
                    await RunVisionAsync(bytes, docType, tessText, result, ct);
                }
            }
            else
            {
                string text;
                bool hasText = true;
                if (kind == TypeDetector.Kind.Pdf)
                {
                    var (t, ok) = PdfTextExtractor.Extract(bytes);
                    text = t;
                    hasText = ok;
                }
                else if (kind == TypeDetector.Kind.Word) text = WordExtractor.Extract(bytes);
                else if (kind == TypeDetector.Kind.Excel) text = ExcelExtractor.Extract(bytes);
                else throw new NotSupportedException($"Unsupported: {kind}");

                result.RawText = text;

                if (IsMulkiyaText(text))
                {
                    docType = "Mulkiya";
                    result.DocType = docType;
                }

                if (kind == TypeDetector.Kind.Pdf && !hasText)
                    await RunVisionAsync(bytes, docType, null, result, ct);
                else
                    await RunTextAsync(text, docType, result, ct);
            }
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Extraction failed for {File}", fileName);
            result.Status = "Failed";
            result.ErrorMessage = ex.Message;
            result.ReviewRequired = true;
            result.Confidence = 0;
        }

        sw.Stop();
        result.DurationMs = sw.ElapsedMilliseconds;
        return result;
    }

    private static bool IsMulkiyaText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        return text.Contains("Vehicle License", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Mulkiya", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Traffic Plate No", StringComparison.OrdinalIgnoreCase)
            || text.Contains("T. C. No", StringComparison.OrdinalIgnoreCase)
            || text.Contains("رخصة مركبة")
            || text.Contains("صنف اللوحة")
            || text.Contains("الرمز المروري");
    }

    private static string MapExt(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => ".jpg",
        ".bmp" => ".bmp",
        ".tif" or ".tiff" => ".tiff",
        _ => ".png"
    };

    private async Task RunVisionAsync(byte[] imageBytes, string docType, string? ocrHint, ExtractionResult result, CancellationToken ct)
    {
        await _ollamaGate.WaitAsync(ct);
        try
        {
            var (system, prompt) = docType switch
            {
                "Plate" => (PlatePrompt.SystemPrompt, PlatePrompt.UserPrompt),
                "Mulkiya" => (MulkiyaPrompt.SystemPrompt, MulkiyaPrompt.UserPrompt),
                _ => (GenericPrompt.SystemPrompt, GenericPrompt.BuildUserPrompt("[see attached image]"))
            };

            /*if (!string.IsNullOrWhiteSpace(ocrHint) && ocrHint.Length >= 6)
            {
                prompt += $"\n\n### SUPPLEMENTARY OCR TEXT HINT (Verify visually against the image):\n{ocrHint}";
            }*/

            _log.LogInformation("Calling vision LLM for {DocType}", docType);
            var raw = await _llm.CompleteVisionAsync(prompt, imageBytes, system, ct);
            result.RawText = $"[vision-raw]\n{raw}\n\n[ocr-raw]\n{result.RawText}";
            ApplyLlmResponse(raw, docType, result);
        }
        finally { _ollamaGate.Release(); }
    }

    private async Task RunTextAsync(string text, string docType, ExtractionResult result, CancellationToken ct)
    {
        await _ollamaGate.WaitAsync(ct);
        try
        {
            if (text.Length > 8000) text = text[..8000];

            var (system, prompt) = docType switch
            {
                "Plate" => (PlatePrompt.SystemPrompt, PlatePrompt.BuildFromOcr(text)),
                "Mulkiya" => (MulkiyaPrompt.SystemPrompt, MulkiyaPrompt.BuildFromText(text)),
                _ => (GenericPrompt.SystemPrompt, GenericPrompt.BuildUserPrompt(text))
            };

            var raw = await _llm.CompleteAsync(prompt, system, ct);
            result.RawText = $"{text}\n\n[llm-raw]\n{raw}";
            ApplyLlmResponse(raw, docType, result);
        }
        finally { _ollamaGate.Release(); }
    }

    private void ApplyLlmResponse(string raw, string docType, ExtractionResult result)
    {
        var json = ExtractJson(raw);
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new Exception($"LLM did not return a JSON object (got {doc.RootElement.ValueKind})");

            var fields = new Dictionary<string, object?>();
            foreach (var prop in doc.RootElement.EnumerateObject())
                fields[prop.Name] = ConvertElement(prop.Value);

            var realFields = fields
                .Where(kv => !kv.Key.Equals("validationIssues", StringComparison.OrdinalIgnoreCase))
                .Where(kv => !kv.Key.Equals("notes", StringComparison.OrdinalIgnoreCase))
                .Where(kv => kv.Value != null && !string.IsNullOrWhiteSpace(kv.Value.ToString()))
                .ToList();

            var nonNull = realFields.Count;
            double baseConf;

            if (docType == "Plate")
            {
                var (ok, issues) = PlateValidator.Validate(fields);
                baseConf = Math.Min(0.95, 0.4 + nonNull * 0.10);
                if (!ok)
                {
                    baseConf = Math.Min(baseConf, 0.7);
                    fields["validationIssues"] = issues;
                }

                result.FieldConfidence = new()
                {
                    ["emirate"] = fields.GetValueOrDefault("emirate") != null ? (ok ? 0.92 : 0.6) : 0.0,
                    ["codeEn"] = fields.GetValueOrDefault("codeEn") != null ? (ok ? 0.90 : 0.6) : 0.0,
                    ["codeAr"] = fields.GetValueOrDefault("codeAr") != null ? (ok ? 0.85 : 0.55) : 0.0,
                    ["number"] = fields.GetValueOrDefault("number") != null ? (ok ? 0.95 : 0.6) : 0.0,
                    ["plateColor"] = fields.GetValueOrDefault("plateColor") != null ? 0.90 : 0.0,
                    ["plateCategory"] = fields.GetValueOrDefault("plateCategory") != null ? (ok ? 0.90 : 0.6) : 0.0,
                    ["plateType"] = fields.GetValueOrDefault("plateType") != null ? 0.88 : 0.0,
                    ["plateTypeAr"] = fields.GetValueOrDefault("plateTypeAr") != null ? 0.88 : 0.0
                };
            }
            else if (docType == "Mulkiya")
            {
                // Mulkiya front card typically has ~16 populated fields; full front+back has ~26
                baseConf = Math.Min(0.96, 0.35 + (nonNull * 0.04));
                foreach (var key in fields.Keys)
                {
                    result.FieldConfidence[key] = fields[key] is null ? 0.0 : 0.90;
                }
            }
            else
            {
                baseConf = Math.Min(0.95, 0.4 + nonNull * 0.12);
                foreach (var key in fields.Keys)
                    result.FieldConfidence[key] = fields[key] is null ? 0.4 : 0.85;
            }
            result.Fields = fields;
            result.Confidence = Math.Round(baseConf, 3);
            result.ReviewRequired = result.Confidence < 0.80 || nonNull == 0;
            result.Status = nonNull == 0 ? "EmptyResponse" : "Extracted";
            if (nonNull == 0)
                result.ErrorMessage = "LLM returned no usable fields. See RawText for the raw LLM output.";
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Failed to parse LLM JSON: {Raw}", raw);
            result.Fields = new() { ["rawLlmResponse"] = raw };
            result.Confidence = 0.1;
            result.ReviewRequired = true;
            result.Status = "ParseFailed";
            result.ErrorMessage = ex.Message;
        }
    }
    private static object? ConvertElement(JsonElement el)
    {
        return el.ValueKind switch
        {
            JsonValueKind.String => el.GetString(),
            JsonValueKind.Number => el.TryGetInt64(out var i) ? i : el.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            JsonValueKind.Array => el.EnumerateArray().Select(ConvertElement).ToList(),
            JsonValueKind.Object => el.EnumerateObject().ToDictionary(p => p.Name, p => ConvertElement(p.Value)),
            _ => el.ToString()
        };
    }
    private static string ExtractJson(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "{}";
        // 1. Strip ... blocks if qwen3-vl emits reasoning tags
        var cleaned = Regex.Replace(raw, @"[\s\S]*?", string.Empty, RegexOptions.IgnoreCase).Trim();
        // 2. Strip markdown code fences json ... 
        cleaned = Regex.Replace(cleaned, @"^(?:json)?\s*|\s*$", string.Empty, RegexOptions.IgnoreCase).Trim();
        // 3. Extract outermost { ... } object
        var start = cleaned.IndexOf('{');
        var end = cleaned.LastIndexOf('}');
        if (start >= 0 && end > start)
            return cleaned[start..(end + 1)];
        return cleaned;
    }
}


/*
 using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using UaeDocs.Core.Contracts;
using UaeDocs.Core.Extraction;
using UaeDocs.Core.Interfaces;
using UaeDocs.Core.Prompts;
using UaeDocs.Core.Validation;

namespace UaeDocs.Core.Pipeline;

public class DocumentPipeline
{
    private readonly ILlmProvider _llm;
    private readonly ILogger<DocumentPipeline> _log;
    private static readonly SemaphoreSlim _ollamaGate = new(2, 2);

    public DocumentPipeline(ILlmProvider llm, ILogger<DocumentPipeline> log)
    {
        _llm = llm;
        _log = log;
    }

    public async Task<ExtractionResult> ProcessAsync(string fileName, string mimeType, byte[] bytes, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var result = new ExtractionResult { FileName = fileName, Provider = _llm.Name };
        var kind = TypeDetector.Detect(fileName, mimeType);
        var docType = TypeDetector.GuessDocType(fileName, kind == TypeDetector.Kind.Image);
        result.DocType = docType;

        try
        {
            if (kind == TypeDetector.Kind.Image)
            {
                // FAST PATH: Tesseract OCR first (2-5s)
                var tessText = TesseractCliExtractor.TryExtract(bytes, MapExt(fileName));

                if (!string.IsNullOrWhiteSpace(tessText) && tessText.Length >= 10)
                {
                    _log.LogInformation("Tesseract OCR succeeded ({Len} chars) — using text pipeline (fast)", tessText.Length);
                    result.RawText = tessText;
                    await RunTextAsync(tessText, docType, result, ct);
                }
                else
                {
                    _log.LogWarning("Tesseract OCR failed or returned too little text — falling back to vision LLM (slow)");
                    result.RawText = "[ocr-failed]";
                    await RunVisionAsync(bytes, docType, result, ct);
                }
            }
            else
            {
                string text;
                bool hasText = true;
                if (kind == TypeDetector.Kind.Pdf)
                {
                    var (t, ok) = PdfTextExtractor.Extract(bytes);
                    text = t; hasText = ok;
                }
                else if (kind == TypeDetector.Kind.Word) text = WordExtractor.Extract(bytes);
                else if (kind == TypeDetector.Kind.Excel) text = ExcelExtractor.Extract(bytes);
                else throw new NotSupportedException($"Unsupported: {kind}");

                result.RawText = text;
                if (kind == TypeDetector.Kind.Pdf && !hasText)
                    await RunVisionAsync(bytes, docType, result, ct);
                else
                    await RunTextAsync(text, docType, result, ct);
            }
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Extraction failed for {File}", fileName);
            result.Status = "Failed";
            result.ErrorMessage = ex.Message;
            result.ReviewRequired = true;
            result.Confidence = 0;
        }

        sw.Stop();
        result.DurationMs = sw.ElapsedMilliseconds;
        return result;
    }

    private static string MapExt(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => ".jpg",
        ".bmp" => ".bmp",
        ".tif" or ".tiff" => ".tiff",
        _ => ".png"
    };

    private async Task RunVisionAsync(byte[] imageBytes, string docType, ExtractionResult result, CancellationToken ct)
    {
        await _ollamaGate.WaitAsync(ct);
        try
        {
            var prompt = docType == "Plate" ? PlatePrompt.UserPrompt : GenericPrompt.BuildUserPrompt("[see attached image]");
            var system = docType == "Plate" ? PlatePrompt.SystemPrompt : GenericPrompt.SystemPrompt;
            _log.LogInformation("Calling vision LLM for {DocType}", docType);
            var raw = await _llm.CompleteVisionAsync($"{system}\n\n{prompt}", imageBytes, ct);
            result.RawText = $"[vision-raw]\n{raw}\n\n[ocr-raw]\n{result.RawText}";
            ApplyLlmResponse(raw, docType, result);
        }
        finally { _ollamaGate.Release(); }
    }

    private async Task RunTextAsync(string text, string docType, ExtractionResult result, CancellationToken ct)
    {
        await _ollamaGate.WaitAsync(ct);
        try
        {
            if (text.Length > 8000) text = text[..8000];
            var prompt = docType == "Plate" ? PlatePrompt.BuildFromOcr(text) : GenericPrompt.BuildUserPrompt(text);
            var system = docType == "Plate" ? PlatePrompt.SystemPrompt : GenericPrompt.SystemPrompt;
            var raw = await _llm.CompleteAsync(prompt, system, ct);
            result.RawText = $"{text}\n\n[llm-raw]\n{raw}";
            ApplyLlmResponse(raw, docType, result);
        }
        finally { _ollamaGate.Release(); }
    }

    private void ApplyLlmResponse(string raw, string docType, ExtractionResult result)
    {
        var json = ExtractJson(raw);
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new Exception($"LLM did not return a JSON object (got {doc.RootElement.ValueKind})");

            var fields = new Dictionary<string, object?>();
            foreach (var prop in doc.RootElement.EnumerateObject())
                fields[prop.Name] = ConvertElement(prop.Value);

            var realFields = fields
                .Where(kv => !kv.Key.Equals("validationIssues", StringComparison.OrdinalIgnoreCase))
                .Where(kv => kv.Value != null && !string.IsNullOrWhiteSpace(kv.Value.ToString()))
                .ToList();

            var nonNull = realFields.Count;
            var baseConf = Math.Min(0.95, 0.4 + nonNull * 0.12);

            if (docType == "Plate")
            {
                var (ok, issues) = PlateValidator.Validate(fields);
                if (!ok)
                {
                    baseConf = Math.Min(baseConf, 0.7);
                    fields["validationIssues"] = issues;
                }
                result.FieldConfidence = new()
                {
                    ["emirate"] = ok ? 0.9 : 0.6,
                    ["codeEn"] = ok ? 0.9 : 0.6,
                    ["codeAr"] = ok ? 0.85 : 0.55,
                    ["number"] = ok ? 0.95 : 0.6,
                    ["plateCategory"] = ok ? 0.9 : 0.6
                };
            }
            else
            {
                foreach (var key in fields.Keys)
                    result.FieldConfidence[key] = fields[key] is null ? 0.4 : 0.85;
            }

            result.Fields = fields;
            result.Confidence = Math.Round(baseConf, 3);
            result.ReviewRequired = result.Confidence < 0.85 || nonNull == 0;
            result.Status = nonNull == 0 ? "EmptyResponse" : "Extracted";
            if (nonNull == 0)
                result.ErrorMessage = "LLM returned no usable fields. See RawText for the raw LLM output.";
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Failed to parse LLM JSON: {Raw}", raw);
            result.Fields = new() { ["rawLlmResponse"] = raw };
            result.Confidence = 0.1;
            result.ReviewRequired = true;
            result.Status = "ParseFailed";
            result.ErrorMessage = ex.Message;
        }
    }

    private static object? ConvertElement(JsonElement el)
    {
        return el.ValueKind switch
        {
            JsonValueKind.String => el.GetString(),
            JsonValueKind.Number => el.TryGetInt64(out var i) ? i : el.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            JsonValueKind.Array => el.EnumerateArray().Select(ConvertElement).ToList(),
            JsonValueKind.Object => el.EnumerateObject().ToDictionary(p => p.Name, p => ConvertElement(p.Value)),
            _ => el.ToString()
        };
    }

    private static string ExtractJson(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "{}";
        var s = raw.Trim();
        if (s.StartsWith("```json")) s = s[7..];
        else if (s.StartsWith("```")) s = s[3..];
        if (s.EndsWith("```")) s = s[..^3];
        s = s.Trim();
        var start = s.IndexOf('{');
        var end = s.LastIndexOf('}');
        if (start >= 0 && end > start) s = s.Substring(start, end - start + 1);
        return s;
    }
}
*/