using UaeDocs.Core.Contracts;

namespace UaeDocs.Core.Interfaces;

public interface ILlmProvider
{
    string Name { get; }
    Task<string> CompleteAsync(string prompt, string? systemPrompt, CancellationToken ct = default);
    //Task<string> CompleteVisionAsync(string prompt, byte[] imageBytes, CancellationToken ct = default);
    Task<string> CompleteVisionAsync(string prompt, byte[] imageBytes, string? systemPrompt = null, CancellationToken ct = default);

}

public interface IExtractionRepository
{
    Task<Guid> SaveDocumentAsync(string fileName, string mimeType, string docType, byte[] bytes);
    Task<Guid> SaveExtractionAsync(Guid documentId, ExtractionResult result);
    Task<ExtractionRecord?> GetAsync(Guid extractionId);
    Task<bool> ApplyCorrectionAsync(Guid extractionId, Dictionary<string, object?> correctedFields, string reason);
}

public interface IDashboardRepository
{
    Task<DashboardStats> GetStatsAsync();
}
