using UaeDocs.Api.Endpoints;
using UaeDocs.Core.Interfaces;
using UaeDocs.Core.Pipeline;
using UaeDocs.Core.Providers;
using UaeDocs.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHttpClient<OllamaLlmProvider>();
builder.Services.AddSingleton<ILlmProvider>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var provider = (cfg["Extraction:DefaultProvider"] ?? "ollama").ToLowerInvariant();
    return provider switch
    {
        "openai" => new OpenAiLlmProvider(cfg),
        _ => sp.GetRequiredService<OllamaLlmProvider>()
    };
});
builder.Services.AddScoped<IExtractionRepository, ExtractionRepository>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<DocumentPipeline>();

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 100L * 1024 * 1024;
});

var app = builder.Build();
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok", utc = DateTime.UtcNow }));
app.MapExtractEndpoints();
app.MapDashboardEndpoints();
app.Run();
