using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Ispvu.Core;

namespace Ispvu.Desktop;

public partial class MainWindow : Window
{
    private readonly HttpClient _agent = new() { BaseAddress = new Uri("http://127.0.0.1:5137"), Timeout = TimeSpan.FromSeconds(90) };
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
    private MeasurementSettings _settings = new();
    private bool _agentOnline;

    public MainWindow()
    {
        InitializeComponent();
        Opened += async (_, _) =>
        {
            await RefreshAsync();
            if (!_agentOnline && TryStartBundledAgent())
            {
                AgentStatusText.Text = "Starting local monitor…";
                await Task.Delay(1200);
                await RefreshAsync();
            }
        };
    }

    private static bool TryStartBundledAgent()
    {
        try
        {
            var agentDll = Path.Combine(AppContext.BaseDirectory, "agent", "Ispvu.Agent.dll");
            if (!File.Exists(agentDll)) return false;
            Process.Start(new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"\"{agentDll}\"",
                WorkingDirectory = Path.GetDirectoryName(agentDll)!,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            return true;
        }
        catch { return false; }
    }

    private void ConfigureToken()
    {
        if (_agent.DefaultRequestHeaders.Contains("X-ISPvu-Token")) return;
        var tokenFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ISPvu", "agent.token");
        if (File.Exists(tokenFile)) _agent.DefaultRequestHeaders.Add("X-ISPvu-Token", File.ReadAllText(tokenFile).Trim());
    }

    private async Task RefreshAsync()
    {
        ConfigureToken();
        try
        {
            using var health = await _agent.GetAsync("/health");
            _agentOnline = health.IsSuccessStatusCode;
            AgentStatusText.Text = _agentOnline ? "Monitor is running" : "Monitor needs attention";
            if (!_agentOnline) return;

            _settings = await _agent.GetFromJsonAsync<MeasurementSettings>("/api/settings", _json) ?? new MeasurementSettings();
            var history = await _agent.GetFromJsonAsync<List<SpeedTestResult>>("/api/history?limit=100", _json) ?? [];
            ApplyHistory(history);
        }
        catch
        {
            _agentOnline = false;
            AgentStatusText.Text = "Monitor is not running";
            NextTestText.Text = "Start the ISPvu Agent to enable background checks";
        }
    }

    private void ApplyHistory(IReadOnlyList<SpeedTestResult> history)
    {
        var ordered = history.OrderByDescending(x => x.Timestamp).ToArray();
        var summary = MeasurementStatistics.Summarize(ordered, _settings.EffectivePlan);
        var latest = summary.Latest;
        SampleCountText.Text = $"{summary.TotalTests} sample{(summary.TotalTests == 1 ? "" : "s")}";
        PlanNameText.Text = $"{_settings.EffectivePlan.DownloadMbps:0} Mbps • {_settings.EffectivePlan.IspName}";
        NextTestText.Text = $"Checks every {_settings.IntervalMinutes} minutes";

        if (latest is not null)
        {
            DownloadText.Text = latest.DownloadMbps.ToString("0.0");
            UploadText.Text = latest.UploadMbps.ToString("0.0");
            LatencyText.Text = latest.LatencyMs.ToString("0");
            PlanPercentText.Text = latest.PlanPerformancePercent(_settings.EffectivePlan.DownloadMbps).ToString("0");
            DownloadComparisonText.Text = $"{latest.PlanPerformancePercent(_settings.EffectivePlan.DownloadMbps):0}% of your download plan";
            LatencyQualityText.Text = latest.LatencyMs < 40 ? "Excellent response time" : latest.LatencyMs < 80 ? "Good response time" : "Elevated response time";
            CurrentNetworkText.Text = latest.NetworkType;
            ProbeList.ItemsSource = latest.Probes.Select(p => new ProbeRow(p.Name[..1], p.Name, p.Category, p.Reachable ? $"{p.LatencyMs:0} ms" : "—", p.Reachable ? "ONLINE" : "UNREACHABLE")).ToArray();
        }
        else
        {
            ProbeList.ItemsSource = new[]
            {
                new ProbeRow("G", "Google", "Search", "—", "WAITING"),
                new ProbeRow("Y", "YouTube", "Video", "—", "WAITING"),
                new ProbeRow("N", "Netflix", "Streaming", "—", "WAITING"),
                new ProbeRow("M", "Microsoft", "Cloud", "—", "WAITING")
            };
        }

        PerformanceChart.Values = ordered.Where(x => x.Success).Take(14).Reverse().Select(x => x.DownloadMbps).ToArray();
        PerformanceChart.Goal = _settings.EffectivePlan.DownloadMbps * _settings.EffectivePlan.PerformanceTargetPercent / 100d;
        HistoryList.ItemsSource = ordered.Take(6).Select(x => new HistoryRow(
            x.Timestamp.ToLocalTime().ToString("ddd, dd MMM"),
            x.Timestamp.ToLocalTime().ToString("HH:mm:ss"),
            $"↓ {x.DownloadMbps:0.0} Mbps",
            $"↑ {x.UploadMbps:0.0} Mbps",
            $"{x.LatencyMs:0} ms",
            x.Success ? "VERIFIED" : "FAILED")).ToArray();
    }

    private async void RunTest_Click(object? sender, RoutedEventArgs e)
    {
        RunTestButton.IsEnabled = false;
        RunTestButton.Content = "Testing connection…";
        try
        {
            if (!_agentOnline) await RefreshAsync();
            if (!_agentOnline)
            {
                RunTestButton.Content = "Start the monitor first";
                return;
            }
            using var response = await _agent.PostAsJsonAsync("/api/tests/run", new RunTestRequest(), _json);
            response.EnsureSuccessStatusCode();
            await RefreshAsync();
            RunTestButton.Content = "Test complete ✓";
        }
        catch
        {
            RunTestButton.Content = "Test failed — retry";
        }
        finally
        {
            await Task.Delay(1200);
            RunTestButton.Content = "Run speed test";
            RunTestButton.IsEnabled = true;
        }
    }

    private async void ExportReport_Click(object? sender, RoutedEventArgs e)
    {
        if (!_agentOnline) return;
        var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        Directory.CreateDirectory(downloads);
        var file = Path.Combine(downloads, $"ispvu-report-{DateTime.Now:yyyy-MM-dd-HHmm}.csv");
        var bytes = await _agent.GetByteArrayAsync("/api/export.csv");
        await File.WriteAllBytesAsync(file, bytes);
        Process.Start(new ProcessStartInfo { FileName = downloads, UseShellExecute = true });
    }

    private sealed record ProbeRow(string Initial, string Name, string Category, string Latency, string Status);
    private sealed record HistoryRow(string Date, string Time, string Download, string Upload, string Latency, string Status);
}
