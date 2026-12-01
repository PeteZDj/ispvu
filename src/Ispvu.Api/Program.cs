using System.Buffers;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddPolicy("ispvu-web", policy =>
    policy.WithOrigins(builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ??
                       ["https://ispvu.afrosoftware.com", "http://localhost:3000", "http://localhost:3001"])
          .AllowAnyHeader()
          .AllowAnyMethod()));
builder.Services.AddRateLimiter(options => options.AddFixedWindowLimiter("speed-test", limiter =>
{
    limiter.PermitLimit = 30;
    limiter.Window = TimeSpan.FromMinutes(1);
    limiter.QueueLimit = 2;
}));

var app = builder.Build();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        context.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        context.Context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    }
});
app.UseCors("ispvu-web");
app.UseRateLimiter();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "ISPvu API",
    utc = DateTimeOffset.UtcNow,
    version = typeof(Program).Assembly.GetName().Version?.ToString()
}));

app.MapGet("/api/v1/speed/download", async (HttpContext context, int? bytes, CancellationToken ct) =>
{
    var total = Math.Clamp(bytes ?? 10_000_000, 0, 100_000_000);
    context.Response.ContentType = "application/octet-stream";
    context.Response.ContentLength = total;
    context.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
    context.Response.Headers["X-ISPvu-Server"] = Environment.MachineName;

    var buffer = ArrayPool<byte>.Shared.Rent(128 * 1024);
    try
    {
        RandomNumberGenerator.Fill(buffer.AsSpan(0, Math.Min(buffer.Length, total)));
        var remaining = total;
        while (remaining > 0)
        {
            var count = Math.Min(remaining, buffer.Length);
            await context.Response.Body.WriteAsync(buffer.AsMemory(0, count), ct);
            remaining -= count;
        }
    }
    finally
    {
        ArrayPool<byte>.Shared.Return(buffer);
    }
}).RequireRateLimiting("speed-test");

app.MapPost("/api/v1/speed/upload", async (HttpContext context, CancellationToken ct) =>
{
    const int maxBytes = 20_000_000;
    var buffer = ArrayPool<byte>.Shared.Rent(128 * 1024);
    long received = 0;
    try
    {
        int read;
        while ((read = await context.Request.Body.ReadAsync(buffer, ct)) > 0)
        {
            received += read;
            if (received > maxBytes) return Results.BadRequest(new { error = "Upload test exceeds the 20 MB limit." });
        }
        return Results.Ok(new { receivedBytes = received, serverUtc = DateTimeOffset.UtcNow });
    }
    finally
    {
        ArrayPool<byte>.Shared.Return(buffer);
    }
}).RequireRateLimiting("speed-test");

app.MapGet("/api/v1/endpoints", () => Results.Ok(new[]
{
    new { name = "ISPvu server", category = "Throughput", capability = "download, upload, latency" },
    new { name = "Google", category = "Reachability", capability = "availability and response time" },
    new { name = "YouTube", category = "Reachability", capability = "availability and response time" },
    new { name = "Netflix", category = "Reachability", capability = "availability and response time" },
    new { name = "Microsoft", category = "Reachability", capability = "availability and response time" },
    new { name = "Amazon", category = "Reachability", capability = "availability and response time" }
}));

app.MapFallbackToFile("/dashboard", "dashboard/index.html");
app.MapFallbackToFile("index.html");

app.Run();
