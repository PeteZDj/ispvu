using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.Platform.Storage;
using Ispvu.Core;

namespace Ispvu.Desktop;

public partial class MainWindow : Window
{
    private readonly HttpClient _agent = new() { BaseAddress = new Uri("http://127.0.0.1:5137"), Timeout = TimeSpan.FromSeconds(90) };
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
    private MeasurementSettings _settings = new();
    private bool _agentOnline;
    private bool _allowClose;
    private bool _isTestRunning;
    private readonly bool _startHidden;
    private IReadOnlyList<SpeedTestResult> _history = [];
    private readonly DispatcherTimer _refreshTimer = new() { Interval = TimeSpan.FromMinutes(1) };
    private bool _refreshing;

    public MainWindow() : this(false)
    {
    }

    public MainWindow(bool startHidden)
    {
        _startHidden = startHidden;
        InitializeComponent();
        Closing += MainWindow_Closing;
        PropertyChanged += MainWindow_PropertyChanged;
        _refreshTimer.Tick += async (_, _) => { if (IsVisible && !_isTestRunning) await RefreshAsync(); };
        Closed += (_, _) => _refreshTimer.Stop();
        Opened += async (_, _) =>
        {
            _refreshTimer.Start();
            if (_startHidden)
            {
                Hide();
                (Application.Current as App)?.SetWindowHidden();
            }

            await RefreshAsync();
            if (!_agentOnline && TryStartBundledAgent())
            {
                AgentStatusText.Text = "Starting local monitor…";
                await Task.Delay(1200);
                await RefreshAsync();
            }
        };
    }

    public void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    public void ExitApplication()
    {
        _allowClose = true;
        Close();
    }

    private void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
    {
        if (_allowClose) return;
        e.Cancel = true;
        Hide();
        (Application.Current as App)?.SetWindowHidden();
    }

    private void MainWindow_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != WindowStateProperty || WindowState != WindowState.Minimized) return;

        Dispatcher.UIThread.Post(() =>
        {
            if (WindowState == WindowState.Minimized)
            {
                Hide();
                (Application.Current as App)?.SetWindowHidden();
            }
        });
    }

    private static bool TryStartBundledAgent()
    {
        try
        {
            var agentDll = Path.Combine(AppContext.BaseDirectory, "agent", "Ispvu.Agent.dll");
            var agentExe = Path.Combine(Path.GetDirectoryName(agentDll)!, OperatingSystem.IsWindows() ? "Ispvu.Agent.exe" : "Ispvu.Agent");
            if (!File.Exists(agentExe) && !File.Exists(agentDll)) return false;
            Process.Start(new ProcessStartInfo
            {
                FileName = File.Exists(agentExe) ? agentExe : "dotnet",
                Arguments = File.Exists(agentExe) ? "" : $"\"{agentDll}\"",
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
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            ConfigureToken();
            using var health = await _agent.GetAsync("/health");
            _agentOnline = health.IsSuccessStatusCode;
            AgentStatusText.Text = _agentOnline ? "Monitor is running" : "Monitor needs attention";
            if (!_agentOnline) throw new HttpRequestException();

            _settings = await _agent.GetFromJsonAsync<MeasurementSettings>("/api/settings", _json) ?? new MeasurementSettings();
            _history = await _agent.GetFromJsonAsync<List<SpeedTestResult>>("/api/history?limit=5000", _json) ?? [];
            ApplyHistory(_history);
            (Application.Current as App)?.UpdateMonitorState(true, _settings);
        }
        catch
        {
            _agentOnline = false;
            MonitoringStateText.Text = "Monitor offline";
            AgentStatusText.Text = "Monitor is not running";
            NextTestText.Text = "Start the ISPvu Agent to enable background checks";
            (Application.Current as App)?.UpdateMonitorState(false, _settings);
        }
        finally { _refreshing = false; }
    }

    private void ApplyHistory(IReadOnlyList<SpeedTestResult> history)
    {
        var ordered = history.OrderByDescending(x => x.Timestamp).ToArray();

        var latest = ordered.FirstOrDefault(x => x.Success);
        MonitoringStateText.Text = _settings.AutomaticMonitoring ? "Monitoring active" : "Monitoring paused";
        PlanNameText.Text = $"{_settings.EffectivePlan.DownloadMbps:0} Mbps • {_settings.EffectivePlan.IspName}";
        NextTestText.Text = _settings.AutomaticMonitoring
            ? $"Checks every {_settings.IntervalMinutes} minutes"
            : "Automatic checks are paused";

        if (latest is not null)
        {
            DownloadText.Text = latest.DownloadMbps.ToString("0.0");
            UploadText.Text = latest.UploadMbps.ToString("0.0");
            LatencyText.Text = latest.LatencyMs.ToString("0");
            PlanPercentText.Text = latest.PlanPerformancePercent(_settings.EffectivePlan.DownloadMbps).ToString("0");
            DownloadComparisonText.Text = $"{latest.PlanPerformancePercent(_settings.EffectivePlan.DownloadMbps):0}% of your download plan";
            LatencyQualityText.Text = latest.LatencyMs < 40 ? "Excellent response time" : latest.LatencyMs < 80 ? "Good response time" : "Elevated response time";
            CurrentNetworkText.Text = latest.NetworkType;
            ProbeList.ItemsSource = latest.Probes.Select(p => new ProbeRow(p.Name.FirstOrDefault().ToString(), p.Name, p.Category, p.Reachable ? $"{p.LatencyMs:0} ms" : "—", p.Reachable ? "ONLINE" : "UNREACHABLE")).ToArray();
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

        var days = HistoryRange.SelectedIndex switch { 1 => 7, 2 => 30, _ => 1 };
        var cutoff = DateTimeOffset.UtcNow.AddDays(-days);
        var period = ordered.Where(x => x.Timestamp >= cutoff).ToArray();
        var chart = period.Where(x => x.Success).Take(100).Reverse().Select(x => x.DownloadMbps).ToArray();
        PerformanceChart.Values = chart;
        ChartCaption.Text = chart.Length == 0 ? "No successful tests in this period" : $"Download speed · {chart.Length} most recent successful measurements";
        GoalLabel.Text = $"Goal: {_settings.EffectivePlan.PerformanceTargetPercent:0}% of plan";
        SampleCountText.Text = period.Length == 0 ? "No tests in this period" : $"{Math.Min(period.Length, 50)} of {period.Length} tests";
        PerformanceChart.Goal = _settings.EffectivePlan.DownloadMbps * _settings.EffectivePlan.PerformanceTargetPercent / 100d;
        HistoryList.ItemsSource = period.Take(50).Select(x => new HistoryRow(
            x.Timestamp.ToLocalTime().ToString("ddd, dd MMM"),
            x.Timestamp.ToLocalTime().ToString("HH:mm:ss"),
            $"↓ {x.DownloadMbps:0.0} Mbps",
            $"↑ {x.UploadMbps:0.0} Mbps",
            $"{x.LatencyMs:0} ms",
            x.Success ? "COMPLETED" : "FAILED")).ToArray();
    }

    public async Task<bool> RunSpeedTestAsync()
    {
        if (_isTestRunning) return false;

        _isTestRunning = true;
        RunTestButton.IsEnabled = false;
        RunTestButton.Content = "Testing connection…";
        (Application.Current as App)?.SetTestRunning(true);
        var succeeded = false;
        try
        {
            if (!_agentOnline) await RefreshAsync();
            if (!_agentOnline)
            {
                RunTestButton.Content = "Start the monitor first";
                return false;
            }
            using var response = await _agent.PostAsJsonAsync("/api/tests/run", new RunTestRequest(), _json);
            response.EnsureSuccessStatusCode();
            await RefreshAsync();
            RunTestButton.Content = "Test complete ✓";
            succeeded = true;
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
            _isTestRunning = false;
            (Application.Current as App)?.SetTestRunning(false, succeeded);
        }

        return succeeded;
    }

    public async Task<bool> SetAutomaticScheduleAsync(int? intervalMinutes)
    {
        try
        {
            if (!_agentOnline) await RefreshAsync();
            if (!_agentOnline) return false;

            var updated = intervalMinutes is null
                ? _settings with { AutomaticMonitoring = false }
                : _settings with { AutomaticMonitoring = true, IntervalMinutes = intervalMinutes.Value };

            using var response = await _agent.PutAsJsonAsync("/api/settings", updated, _json);
            response.EnsureSuccessStatusCode();
            _settings = updated;
            MonitoringStateText.Text = _settings.AutomaticMonitoring ? "Monitoring active" : "Monitoring paused";
            NextTestText.Text = _settings.AutomaticMonitoring
                ? $"Checks every {_settings.IntervalMinutes} minutes"
                : "Automatic checks are paused";
            (Application.Current as App)?.UpdateMonitorState(true, _settings);
            return true;
        }
        catch
        {
            (Application.Current as App)?.UpdateMonitorState(false, _settings);
            return false;
        }
    }

    private async void RunTest_Click(object? sender, RoutedEventArgs e)
    {
        await RunSpeedTestAsync();
    }

    private async void ExportReport_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (!_agentOnline) await RefreshAsync();
            if (!_agentOnline) { NextTestText.Text = "Reconnect the monitor to export measurements."; return; }
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions {
                Title = "Save measurement history", SuggestedFileName = $"ispvu-{DateTime.Now:yyyy-MM-dd-HHmm}.csv",
                DefaultExtension = "csv", FileTypeChoices = [new FilePickerFileType("CSV report") { Patterns = ["*.csv"] }]
            });
            if (file == null) return;
            var bytes = await _agent.GetByteArrayAsync("/api/export.csv");
            await using var stream = await file.OpenWriteAsync();
            if (stream.CanSeek) stream.SetLength(0);
            await stream.WriteAsync(bytes);
            NextTestText.Text = $"Saved {file.Name}";
        }
        catch (Exception) { NextTestText.Text = "Report could not be saved. Check the monitor and destination."; }
    }

    private void Overview_Click(object? sender, RoutedEventArgs e) => DashboardScroll.ScrollToHome();
    private void History_Click(object? sender, RoutedEventArgs e) => SampleCountText.BringIntoView();
    private void Destinations_Click(object? sender, RoutedEventArgs e) => ProbeList.BringIntoView();
    private void Range_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && _agentOnline) ApplyHistory(_history);
    }

    private async void Settings_Click(object? sender, RoutedEventArgs e)
    {
        if (!_agentOnline) await RefreshAsync();
        if (!_agentOnline) { NextTestText.Text = "Reconnect the monitor to change settings."; return; }
        var dialog = new MonitorSettingsWindow(_settings);
        var chosen = await dialog.ShowDialog<MeasurementSettings?>(this);
        if (chosen == null) return;
        try
        {
            using var response = await _agent.PutAsJsonAsync("/api/settings", chosen, _json);
            response.EnsureSuccessStatusCode();
            await RefreshAsync();
        }
        catch (HttpRequestException) { NextTestText.Text = "The monitor could not save your settings."; }
        catch (TaskCanceledException) { NextTestText.Text = "Settings request timed out. Refresh to check the saved values."; }
    }

    private sealed record ProbeRow(string Initial, string Name, string Category, string Latency, string Status);
    private sealed record HistoryRow(string Date, string Time, string Download, string Upload, string Latency, string Status);
}
