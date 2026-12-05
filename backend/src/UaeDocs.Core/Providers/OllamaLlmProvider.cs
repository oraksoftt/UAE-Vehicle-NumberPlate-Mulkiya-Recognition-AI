using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SixLabors.ImageSharp.Formats.Jpeg;
using System.Text;
using System.Text.Json;
using UaeDocs.Core.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;

namespace UaeDocs.Core.Providers;


public class OllamaLlmProvider : ILlmProvider
{
    private readonly HttpClient _http;
    private readonly string _endpoint;
    private readonly string _visionModel;
    private readonly string _textModel;
    private readonly ILogger<OllamaLlmProvider> _log;

    public string Name => $"ollama:{_visionModel}";

    public OllamaLlmProvider(HttpClient http, IConfiguration cfg, ILogger<OllamaLlmProvider> log)
    {
        _http = http;
        _log = log;
        _endpoint = cfg["Extraction:Providers:ollama:Endpoint"] ?? "http://localhost:11434";
        _visionModel = cfg["Extraction:Providers:ollama:VisionModel"] ?? "qwen3-vl:8b";
        _textModel = cfg["Extraction:Providers:ollama:TextModel"] ?? "qwen2.5:7b-instruct";
        //var timeout = cfg.GetValue<int>("Extraction:Providers:ollama:TimeoutSeconds", 120);
        var timeout = int.TryParse(cfg["Extraction:Providers:ollama:TimeoutSeconds"], out var configuredTimeout) ? configuredTimeout : 180;
        _http.Timeout = TimeSpan.FromSeconds(timeout);
    }

    public async Task<string> CompleteAsync(string prompt, string? systemPrompt, CancellationToken ct = default)
    {
        var payload = new
        {
            model = _textModel,
            prompt,
            system = systemPrompt ?? "",
            stream = false,
            format = "json",
            options = new { temperature = 0.0, num_predict = 800, num_ctx = 4096 }
        };
        return await PostAsync(payload, "text", ct);
    }
    public async Task<string> CompleteVisionAsync(string prompt, byte[] imageBytes, string? systemPrompt = null, CancellationToken ct = default)
    {
        imageBytes = ResizeForVision(imageBytes);
        var b64 = Convert.ToBase64String(imageBytes);
        _log.LogInformation("Vision request: model={Model}, imageBytes={Size}, b64Len={B64Len}",
            _visionModel, imageBytes.Length, b64.Length);

        var payload = new
        {
            model = _visionModel,
            prompt,
            system = systemPrompt ?? "",
            images = new[] { b64 },
            stream = false,
            think = false, // CRITICAL for qwen3-vl so it doesn't waste 400s thinking
            format = "json",
            options = new
            {
                temperature = 0.0,
                num_predict = 1024,
                num_ctx = 4096,
                num_thread = 4
            }
        };
        return await PostAsync(payload, "vision", ct);
    }

    private static byte[] ResizeForVision(byte[] imageBytes, int maxDimension = 1024)
    {
        using var image = Image.Load(imageBytes);
        if (image.Width <= maxDimension && image.Height <= maxDimension)
            return imageBytes;

        var ratio = Math.Min((double)maxDimension / image.Width, (double)maxDimension / image.Height);
        var newWidth = (int)(image.Width * ratio);
        var newHeight = (int)(image.Height * ratio);

        image.Mutate(x => x.Resize(newWidth, newHeight));
        using var ms = new MemoryStream();
        image.Save(ms, new JpegEncoder { Quality = 85 });
        return ms.ToArray();
    }
   
    private async Task<string> PostAsync(object payload, string kind, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            using var resp = await _http.PostAsync(_endpoint + "/api/generate", content, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            sw.Stop();

            if (!resp.IsSuccessStatusCode)
            {
                _log.LogError("Ollama {Kind} error {Status} after {Ms}ms: {Body}",
                    kind, resp.StatusCode, sw.ElapsedMilliseconds, body);
                throw new Exception($"Ollama returned {resp.StatusCode}: {body}");
            }

            using var doc = JsonDocument.Parse(body);
            var response = doc.RootElement.TryGetProperty("response", out var r) ? (r.GetString() ?? "") : "";

            _log.LogInformation("Ollama {Kind} success in {Ms}ms, response length={Len}. Raw (first 500): {Raw}",
                kind, sw.ElapsedMilliseconds, response.Length,response.Length > 500 ? response[..500] : response);

            return response;
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            sw.Stop();
            _log.LogError("Ollama {Kind} TIMEOUT after {Ms}ms", kind, sw.ElapsedMilliseconds);
            throw new TimeoutException($"Ollama {kind} request timed out. Model may be too slow on CPU. Try a smaller model.");
        }
    }
}