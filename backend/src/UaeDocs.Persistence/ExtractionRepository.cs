using System.Text.Encodings.Web;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using UaeDocs.Core.Contracts;
using UaeDocs.Core.Interfaces;

namespace UaeDocs.Persistence;

public class ExtractionRepository : IExtractionRepository
{
    private readonly string _conn;

    // Preserves readable Arabic UTF-8 characters instead of escaping them as \uXXXX
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public ExtractionRepository(IConfiguration cfg) => _conn = cfg.GetConnectionString("Default")!;

    private SqlConnection Open() => new SqlConnection(_conn);

    public async Task<Guid> SaveDocumentAsync(string fileName, string mimeType, string docType, byte[] bytes)
    {
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
        await using var c = Open();
        var id = Guid.NewGuid();
        await c.ExecuteAsync(
            @"INSERT INTO dbo.Documents (Id, FileName, MimeType, DocType, FileHash, FileSize, FileBytes)
              VALUES (@Id, @FileName, @MimeType, @DocType, @FileHash, @FileSize, @FileBytes)",
            new { Id = id, FileName = fileName, MimeType = mimeType, DocType = docType, FileHash = hash, FileSize = (long)bytes.Length, FileBytes = bytes });
        return id;
    }

    public async Task<Guid> SaveExtractionAsync(Guid documentId, ExtractionResult r)
    {
        var id = Guid.NewGuid();
        await using var c = Open();

        await c.ExecuteAsync(
            @"INSERT INTO dbo.Extractions
              (Id, DocumentId, DocType, Status, Provider, ReviewRequired, Confidence,
               FieldsJson, FieldConfidenceJson, RawText, ErrorMessage, DurationMs)
              VALUES (@Id, @DocumentId, @DocType, @Status, @Provider, @ReviewRequired, @Confidence,
               @FieldsJson, @FieldConfidenceJson, @RawText, @ErrorMessage, @DurationMs);

              UPDATE dbo.Documents SET DocType = @DocType WHERE Id = @DocumentId AND DocType <> @DocType;",
            new
            {
                Id = id,
                DocumentId = documentId,
                DocType = r.DocType,
                Status = r.Status,
                Provider = r.Provider,
                ReviewRequired = r.ReviewRequired,
                Confidence = r.Confidence,
                FieldsJson = JsonSerializer.Serialize(r.Fields, JsonOpts),
                FieldConfidenceJson = JsonSerializer.Serialize(r.FieldConfidence, JsonOpts),
                RawText = r.RawText,
                ErrorMessage = r.ErrorMessage,
                DurationMs = r.DurationMs
            });

        return id;
    }

    public async Task<ExtractionRecord?> GetAsync(Guid extractionId)
    {
        await using var c = Open();
        return await c.QueryFirstOrDefaultAsync<ExtractionRecord>(
            @"SELECT e.Id, e.DocumentId, d.FileName, e.DocType, e.Status, e.Provider,
                     e.ReviewRequired, e.Confidence, e.FieldsJson, e.FieldConfidenceJson,
                     e.RawText, e.ErrorMessage, e.DurationMs, e.CreatedAt
              FROM dbo.Extractions e JOIN dbo.Documents d ON d.Id = e.DocumentId
              WHERE e.Id = @Id", new { Id = extractionId });
    }

    public async Task<bool> ApplyCorrectionAsync(Guid extractionId, Dictionary<string, object?> correctedFields, string reason)
    {
        await using var c = Open();
        var rec = await GetAsync(extractionId);
        if (rec is null) return false;

        var current = JsonSerializer.Deserialize<Dictionary<string, object?>>(rec.FieldsJson) ?? new();
        foreach (var kv in correctedFields)
        {
            var orig = current.TryGetValue(kv.Key, out var v) ? v?.ToString() : null;
            current[kv.Key] = kv.Value;
            await c.ExecuteAsync(
                @"INSERT INTO dbo.Corrections (ExtractionId, FieldName, OriginalValue, CorrectedValue, Reason)
                  VALUES (@ExtractionId, @FieldName, @OriginalValue, @CorrectedValue, @Reason)",
                new { ExtractionId = extractionId, FieldName = kv.Key, OriginalValue = orig, CorrectedValue = kv.Value?.ToString(), Reason = reason });
        }
        await c.ExecuteAsync(
            "UPDATE dbo.Extractions SET FieldsJson = @Json, ReviewRequired = 0 WHERE Id = @Id",
            new { Json = JsonSerializer.Serialize(current, JsonOpts), Id = extractionId });
        return true;
    }
}
