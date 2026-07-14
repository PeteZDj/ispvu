using System.Security.Cryptography;
using System.Text;
using Ispvu.Agent;
using Ispvu.Core;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService(options => options.ServiceName = "ISPvu Monitor");
builder.Host.UseSystemd();
builder.WebHost.UseUrls(builder.Configuration["ISPvu:AgentUrl"] ?? "http://127.0.0.1:5137");
builder.Services.AddSingleton<MeasurementRepository>();
builder.Services.AddSingleton<TestCoordinator>();
builder.Services.AddHostedService<MonitoringWorker>();
builder.Services.AddHttpClient<SpeedTestEngine>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("ISPvu/1.0 (+https://ispvu.afrosoftware.com)");
});

var app = builder.Build();
var repository = app.Services.GetRequiredService<MeasurementRepository>();
await repository.InitializeAsync();

var token = EnsureAgentToken();
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/health" ||
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(context.Request.Headers["X-ISPvu-Token"].ToString()),
            Encoding.UTF8.GetBytes(token)))
    {
        await next();
        return;
    }
    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
});

app.MapGet("/health", (TestCoordinator coordinator) => Results.Ok(new
{
    status = "healthy",
    agent = "ISPvu Monitor",
    runningTest = coordinator.IsRunning,
    version = typeof(Program).Assembly.GetName().Version?.ToString()
}));

app.MapGet("/api/history", async (int? limit, MeasurementRepository store, CancellationToken ct) =>
    Results.Ok(await store.GetRecentAsync(limit ?? 500, ct)));

app.MapGet("/api/settings", async (MeasurementRepository store, CancellationToken ct) =>
    Results.Ok(await store.GetSettingsAsync(ct)));

app.MapPut("/api/settings", async (MeasurementSettings settings, MeasurementRepository store, CancellationToken ct) =>
{
    await store.SaveSettingsAsync(settings, ct);
    return Results.NoContent();
});

app.MapGet("/api/summary", async (MeasurementRepository store, CancellationToken ct) =>
{
    var settings = await store.GetSettingsAsync(ct);
    var history = await store.GetRecentAsync(10_000, ct);
    return Results.Ok(MeasurementStatistics.Summarize(history, settings.EffectivePlan));
});

app.MapPost("/api/tests/run", async (RunTestRequest? request, TestCoordinator coordinator, CancellationToken ct) =>
{
    var result = await coordinator.RunAsync(request, ct);
    return result is null ? Results.Conflict(new { error = "A measurement is already running." }) : Results.Ok(result);
});

app.MapGet("/api/export.csv", async (MeasurementRepository store, CancellationToken ct) =>
{
    var history = await store.GetRecentAsync(10_000, ct);
    var csv = new StringBuilder("Timestamp,Download Mbps,Upload Mbps,Latency ms,Jitter ms,Success,Endpoint,Record Hash\r\n");
    foreach (var item in history.OrderBy(x => x.Timestamp))
        csv.AppendLine($"{item.Timestamp:O},{item.DownloadMbps:F2},{item.UploadMbps:F2},{item.LatencyMs:F2},{item.JitterMs:F2},{item.Success},\"{item.Endpoint.Replace("\"", "\"\"")}\",{item.RecordHash}");
    return Results.File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"ispvu-report-{DateTime.UtcNow:yyyy-MM-dd}.csv");
});

app.Run();

static string EnsureAgentToken()
{
    if (File.Exists(LocalPaths.TokenFile)) return File.ReadAllText(LocalPaths.TokenFile).Trim();
    var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    File.WriteAllText(LocalPaths.TokenFile, token);
    return token;
}
