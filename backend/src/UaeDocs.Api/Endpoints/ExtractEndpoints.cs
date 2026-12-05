using System.Text.Json;
using UaeDocs.Core.Interfaces;
using UaeDocs.Core.Pipeline;

namespace UaeDocs.Api.Endpoints;

public static class ExtractEndpoints
{
    public static void MapExtractEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/extract");

        g.MapPost("/", async (HttpRequest req, DocumentPipeline pipeline, IExtractionRepository repo, CancellationToken ct) =>
        {
            if (!req.HasFormContentType) return Results.BadRequest(new { error = "multipart/form-data required" });
            var form = await req.ReadFormAsync(ct);
            var files = form.Files;
            if (files.Count == 0) return Results.BadRequest(new { error = "no files uploaded" });

            var batchId = $"b_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}"[..30];
            var results = new List<object>();

            foreach (var f in files)
            {
                if (f.Length == 0) continue;
                if (f.Length > 20 * 1024 * 1024)
                {
                    results.Add(new { fileName = f.FileName, status = "Failed", error = "file > 20MB" });
                    continue;
                }
                using var ms = new MemoryStream();
                await f.CopyToAsync(ms, ct);
                var bytes = ms.ToArray();

                var r = await pipeline.ProcessAsync(f.FileName, f.ContentType ?? "application/octet-stream", bytes, ct);
                var docId = await repo.SaveDocumentAsync(f.FileName, f.ContentType ?? "application/octet-stream", r.DocType, bytes);
                var extrId = await repo.SaveExtractionAsync(docId, r);
                r.Id = extrId.ToString("N");

                results.Add(new
                {
                    id = r.Id,
                    fileName = r.FileName,
                    docType = r.DocType,
                    status = r.Status,
                    reviewRequired = r.ReviewRequired,
                    confidence = r.Confidence,
                    fields = r.Fields,
                    fieldConfidence = r.FieldConfidence,
                    provider = r.Provider,
                    durationMs = r.DurationMs,
                    errorMessage = r.ErrorMessage,
                    extractedAt = r.ExtractedAt
                });
            }

            return Results.Ok(new { batchId, count = results.Count, results });
        }).DisableAntiforgery();

        g.MapGet("/{id}", async (string id, IExtractionRepository repo) =>
        {
            if (!Guid.TryParse(id, out var gid)) return Results.BadRequest(new { error = "invalid id" });
            var rec = await repo.GetAsync(gid);
            if (rec is null) return Results.NotFound();
            return Results.Ok(new
            {
                id = rec.Id.ToString("N"),
                fileName = rec.FileName,
                docType = rec.DocType,
                status = rec.Status,
                reviewRequired = rec.ReviewRequired,
                confidence = rec.Confidence,
                provider = rec.Provider,
                fields = JsonSerializer.Deserialize<Dictionary<string, object?>>(rec.FieldsJson),
                fieldConfidence = JsonSerializer.Deserialize<Dictionary<string, double>>(rec.FieldConfidenceJson),
                rawText = rec.RawText,
                errorMessage = rec.ErrorMessage,
                durationMs = rec.DurationMs,
                createdAt = rec.CreatedAt
            });
        });

        g.MapPatch("/{id}", async (string id, HttpRequest req, IExtractionRepository repo) =>
        {
            if (!Guid.TryParse(id, out var gid)) return Results.BadRequest(new { error = "invalid id" });
            using var reader = new StreamReader(req.Body);
            var body = await reader.ReadToEndAsync();
            using var doc = JsonDocument.Parse(body);
            var fields = new Dictionary<string, object?>();
            if (doc.RootElement.TryGetProperty("fields", out var f))
            {
                foreach (var p in f.EnumerateObject())
                    fields[p.Name] = p.Value.ValueKind switch
                    {
                        JsonValueKind.String => p.Value.GetString(),
                        JsonValueKind.Number => p.Value.TryGetInt64(out var n) ? n : p.Value.GetDouble(),
                        JsonValueKind.True => true,
                        JsonValueKind.False => false,
                        _ => p.Value.ToString()
                    };
            }
            var reason = doc.RootElement.TryGetProperty("reason", out var rr) ? rr.GetString() : "manual";
            var ok = await repo.ApplyCorrectionAsync(gid, fields, reason ?? "manual");
            return ok ? Results.Ok(new { ok = true }) : Results.NotFound();
        });
    }
}

public static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(this WebApplication app)
    {
        app.MapGet("/api/dashboard/stats", async (IDashboardRepository repo) =>
        {
            var s = await repo.GetStatsAsync();
            return Results.Ok(new
            {
                totalExtractions = s.TotalExtractions,
                plateCount = s.PlateCount,
                mulkiyaCount=s.MulkiyaCount,
                genericDocCount = s.GenericDocCount,
                avgConfidence = Math.Round(s.AvgConfidence, 3),
                reviewPending = s.ReviewPending,
                recent = s.Recent.Select(r => new
                {
                    id = r.Id.ToString("N"),
                    fileName = r.FileName,
                    docType = r.DocType,
                    status = r.Status,
                    reviewRequired = r.ReviewRequired,
                    confidence = r.Confidence,
                    durationMs = r.DurationMs,
                    createdAt = r.CreatedAt
                })
            });
        });
    }
}
