using System.Diagnostics;
using System.Net.Http.Headers;

namespace Ispvu.Core;

public sealed class SpeedTestEngine(HttpClient httpClient)
{
    public const string CloudflareDownloadEndpoint = "https://speed.cloudflare.com/__down";
    public const string CloudflareUploadEndpoint = "https://speed.cloudflare.com/__up";

    private static readonly (string Name, string Category, string Url)[] ServiceEndpoints =
    [
        ("Google", "Search", "https://www.google.com/generate_204"),
        ("YouTube", "Video", "https://www.youtube.com/generate_204"),
        ("Netflix", "Streaming", "https://www.netflix.com/"),
        ("Amazon", "Cloud & retail", "https://www.amazon.com/"),
        ("Microsoft", "Cloud & productivity", "https://www.microsoft.com/"),
        ("Cloudflare", "General test server", "https://speed.cloudflare.com/__down?bytes=0")
    ];

    public async Task<SpeedTestResult> RunAsync(
        MeasurementSettings settings,
        CancellationToken cancellationToken = default)
    {
        var started = DateTimeOffset.UtcNow;
        var probes = new List<EndpointProbe>();
        try
        {
            var latencySamples = new List<double>();
            for (var i = 0; i < 5; i++)
            {
                var sw = Stopwatch.StartNew();
                using var response = await httpClient.GetAsync(
                    $"{CloudflareDownloadEndpoint}?bytes=0&t={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);
                sw.Stop();
                response.EnsureSuccessStatusCode();
                latencySamples.Add(sw.Elapsed.TotalMilliseconds);
            }

            var latency = MeasurementStatistics.Percentile(latencySamples, 0.5);
            var jitter = latencySamples.Count < 2
                ? 0
                : Math.Round(latencySamples.Zip(latencySamples.Skip(1), (a, b) => Math.Abs(a - b)).Average(), 2);

            var downloadMbps = await MeasureDownloadAsync(settings.DownloadBytes, cancellationToken);
            var uploadMbps = await MeasureUploadAsync(settings.UploadBytes, cancellationToken);

            if (settings.ProbeServices)
            {
                foreach (var endpoint in ServiceEndpoints)
                    probes.Add(await ProbeAsync(endpoint.Name, endpoint.Category, endpoint.Url, cancellationToken));
            }

            return new SpeedTestResult(
                Guid.NewGuid(), started, downloadMbps, uploadMbps, latency, jitter, 0, true,
                "Cloudflare Speed Test", "Automatically selected edge",
                settings.DownloadBytes + settings.UploadBytes, DetectNetworkType(),
                typeof(SpeedTestEngine).Assembly.GetName().Version?.ToString() ?? "1.0.0",
                probes);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            return new SpeedTestResult(
                Guid.NewGuid(), started, 0, 0, 0, 0, 100, false,
                "Cloudflare Speed Test", "Unavailable", 0, DetectNetworkType(),
                typeof(SpeedTestEngine).Assembly.GetName().Version?.ToString() ?? "1.0.0",
                probes, ex.Message);
        }
    }

    private async Task<double> MeasureDownloadAsync(int bytes, CancellationToken cancellationToken)
    {
        bytes = Math.Clamp(bytes, 1_000_000, 100_000_000);
        var sw = Stopwatch.StartNew();
        using var response = await httpClient.GetAsync(
            $"{CloudflareDownloadEndpoint}?bytes={bytes}&t={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[128 * 1024];
        long received = 0;
        int read;
        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0) received += read;
        sw.Stop();
        return sw.Elapsed.TotalSeconds <= 0 ? 0 : Math.Round(received * 8d / sw.Elapsed.TotalSeconds / 1_000_000d, 2);
    }

    private async Task<double> MeasureUploadAsync(int bytes, CancellationToken cancellationToken)
    {
        bytes = Math.Clamp(bytes, 250_000, 20_000_000);
        var payload = new byte[bytes];
        Random.Shared.NextBytes(payload);
        using var content = new ByteArrayContent(payload);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        var sw = Stopwatch.StartNew();
        using var response = await httpClient.PostAsync(CloudflareUploadEndpoint, content, cancellationToken);
        sw.Stop();
        response.EnsureSuccessStatusCode();
        return sw.Elapsed.TotalSeconds <= 0 ? 0 : Math.Round(bytes * 8d / sw.Elapsed.TotalSeconds / 1_000_000d, 2);
    }

    private async Task<EndpointProbe> ProbeAsync(
        string name,
        string category,
        string url,
        CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            sw.Stop();
            return new EndpointProbe(name, category, url, response.IsSuccessStatusCode,
                Math.Round(sw.Elapsed.TotalMilliseconds, 2), (int)response.StatusCode);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            sw.Stop();
            return new EndpointProbe(name, category, url, false,
                Math.Round(sw.Elapsed.TotalMilliseconds, 2), null, ex.Message);
        }
    }

    private static string DetectNetworkType() =>
        System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            .Where(x => x.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
            .Select(x => x.NetworkInterfaceType.ToString())
            .FirstOrDefault(x => x is not "Loopback" and not "Tunnel") ?? "Unknown";
}
