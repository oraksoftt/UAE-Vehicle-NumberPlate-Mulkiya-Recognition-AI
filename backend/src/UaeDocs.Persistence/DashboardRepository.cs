using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using UaeDocs.Core.Contracts;
using UaeDocs.Core.Interfaces;

namespace UaeDocs.Persistence;

public class DashboardRepository : IDashboardRepository
{
    private readonly string _conn;
    private readonly ILogger<DashboardRepository> _log;
    public DashboardRepository(IConfiguration cfg, ILogger<DashboardRepository> log)
    {
        _conn = cfg.GetConnectionString("Default")!;
        _log = log;
    }

    public async Task<DashboardStats> GetStatsAsync()
    {
        const int maxRetries = 3;
        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                await using var c = new SqlConnection(_conn);
                var stats = await c.QueryFirstOrDefaultAsync<DashboardStats>(
                    @"SELECT COUNT(*) AS TotalExtractions,
                             ISNULL(SUM(CASE WHEN DocType='Plate' THEN 1 ELSE 0 END), 0) AS PlateCount,
                             ISNULL(SUM(CASE WHEN DocType='Mulkiya' THEN 1 ELSE 0 END), 0) AS MulkiyaCount,
                             ISNULL(SUM(CASE WHEN DocType='GenericDoc' THEN 1 ELSE 0 END), 0) AS GenericDocCount,
                             ISNULL(AVG(CAST(Confidence AS FLOAT)), 0) AS AvgConfidence,
                             ISNULL(SUM(CASE WHEN ReviewRequired=1 THEN 1 ELSE 0 END), 0) AS ReviewPending
                      FROM dbo.Extractions") ?? new DashboardStats();

                var recent = (await c.QueryAsync<ExtractionRecord>(
                    @"SELECT TOP 15 e.Id, e.DocumentId, d.FileName, e.DocType, e.Status, e.Provider,
                             e.ReviewRequired, e.Confidence, e.FieldsJson, e.FieldConfidenceJson,
                             e.RawText, e.ErrorMessage, e.DurationMs, e.CreatedAt
                      FROM dbo.Extractions e
                      JOIN dbo.Documents d ON d.Id = e.DocumentId
                      ORDER BY e.CreatedAt DESC")).ToList();

                stats.Recent = recent;
                return stats;
            }
            catch (SqlException ex) when (attempt < maxRetries)
            {
                _log.LogWarning(ex, "Dashboard query attempt {Attempt} failed, retrying…", attempt);
             //   await Task.Delay(1000 * attempt);
            }
        }

        // All retries failed — return empty so UI stays alive
        return new DashboardStats();
    }
}
