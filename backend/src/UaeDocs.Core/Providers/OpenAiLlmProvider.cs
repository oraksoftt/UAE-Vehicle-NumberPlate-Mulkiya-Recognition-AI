using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using UaeDocs.Core.Interfaces;

namespace UaeDocs.Core.Providers;

public class OpenAiLlmProvider : ILlmProvider
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly string _visionModel;

    public string Name => $"openai:{_model}";

    public OpenAiLlmProvider(IConfiguration cfg)
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(180) };
        _apiKey = cfg["Extraction:Providers:openai:ApiKey"] ?? "";
        _model = cfg["Extraction:Providers:openai:TextModel"] ?? "gpt-4o-mini";
        _visionModel = cfg["Extraction:Providers:openai:VisionModel"] ?? "gpt-4o-mini";
        _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
    }

    public async Task<string> CompleteAsync(string prompt, string? systemPrompt, CancellationToken ct = default)
    {
        var msgs = new List<object>();
        if (!string.IsNullOrWhiteSpace(systemPrompt))
            msgs.Add(new { role = "system", content = systemPrompt });
        msgs.Add(new { role = "user", content = prompt });

        return await ChatAsync(new
        {
            model = _model,
            messages = msgs,
            temperature = 0.0,
            response_format = new { type = "json_object" }
        }, ct);
    }

    public async Task<string> CompleteVisionAsync(string prompt, byte[] imageBytes, string? systemPrompt = null, CancellationToken ct = default)
    {
        var b64 = Convert.ToBase64String(imageBytes);
        var msgs = new List<object>();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
            msgs.Add(new { role = "system", content = systemPrompt });

        msgs.Add(new
        {
            role = "user",
            content = new object[]
            {
                new { type = "text", text = prompt },
                new { type = "image_url", image_url = new { url = $"data:image/jpeg;base64,{b64}" } }
            }
        });

        return await ChatAsync(new
        {
            model = _visionModel,
            messages = msgs,
            temperature = 0.0,
            response_format = new { type = "json_object" }
        }, ct);
    }

    private async Task<string> ChatAsync(object payload, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var resp = await _http.PostAsync("https://api.openai.com/v1/chat/completions", content, ct);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
    }
}
