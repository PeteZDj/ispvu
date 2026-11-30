using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Ispvu.Core;

namespace Ispvu.Desktop;

public partial class App : Application
{
    private MainWindow? _mainWindow;
    private MeasurementSettings _settings = new();
    private bool _monitorOnline;
    private bool _testRunning;
    private TrayIcon? _trayIcon;
    private NativeMenuItem? _trayStatusItem;
    private NativeMenuItem? _scheduleOffItem;
    private NativeMenuItem? _schedule15Item;
    private NativeMenuItem? _schedule30Item;
    private NativeMenuItem? _schedule60Item;
    private NativeMenuItem? _schedule120Item;
    private NativeMenuItem? _schedule240Item;
    private NativeMenuItem? _schedule360Item;

    private NativeMenuItem? _updateItem;
    private readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromHours(4) };
    private bool _checking;
    private async void CheckUpdates_Click(object? sender, EventArgs e) => await CheckUpdatesAsync();

    private async Task CheckUpdatesAsync()
    {
        if (_checking || _updateItem is null) return;
        _checking = true;
        try
        {
            var manager = new Velopack.UpdateManager(new Velopack.Sources.GithubSource("https://github.com/PeteZDj/ispvu", null, false));
            if (!manager.IsInstalled) { _updateItem.Header = "Updates · install the packaged app"; return; }
            _updateItem.Header = "Checking for updates…";
            var update = await manager.CheckForUpdatesAsync();
            if (update != null) await manager.DownloadUpdatesAsync(update);
            _updateItem.Header = update == null ? "Up to date · check again" : "Update ready · applies at next launch";
        }
        catch (Exception) { _updateItem.Header = "Update check failed · retry"; }
        finally { _checking = false; }
    }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        ResolveTrayControls();
    }

    private void ResolveTrayControls()
    {
        var icons = TrayIcon.GetIcons(this);
        _trayIcon = icons?[0];
        var menuItems = _trayIcon?.Menu?.Items;
        _updateItem = menuItems?.OfType<NativeMenuItem>().FirstOrDefault(i => i.Header == "Check for updates");
        _trayStatusItem = menuItems?[5] as NativeMenuItem;
        var scheduleItems = (menuItems?[3] as NativeMenuItem)?.Menu?.Items;
        _scheduleOffItem = scheduleItems?[0] as NativeMenuItem;
        _schedule15Item = scheduleItems?[2] as NativeMenuItem;
        _schedule30Item = scheduleItems?[3] as NativeMenuItem;
        _schedule60Item = scheduleItems?[4] as NativeMenuItem;
        _schedule120Item = scheduleItems?[5] as NativeMenuItem;
        _schedule240Item = scheduleItems?[6] as NativeMenuItem;
        _schedule360Item = scheduleItems?[7] as NativeMenuItem;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var startHidden = Environment.GetCommandLineArgs().Any(arg =>
                string.Equals(arg, "--tray", StringComparison.OrdinalIgnoreCase));
            _mainWindow = new MainWindow(startHidden);
            desktop.MainWindow = _mainWindow;
            _mainWindow.Opened += async (_, _) => await CheckUpdatesAsync();
            _updateTimer.Tick += async (_, _) => await CheckUpdatesAsync();
            _updateTimer.Start();
            desktop.Exit += (_, _) => _updateTimer.Stop();
        }

        base.OnFrameworkInitializationCompleted();
    }

    public void ShowMainWindow()
    {
        Dispatcher.UIThread.Post(() => _mainWindow?.ShowFromTray());
    }

    public void SetWindowHidden()
    {
        if (_testRunning) return;
        if (_trayIcon is not null)
        {
            _trayIcon.ToolTipText = _monitorOnline
                ? "ISPvu — monitoring in the background"
                : "ISPvu — local monitor needs attention";
        }
    }

    public void UpdateMonitorState(bool online, MeasurementSettings settings)
    {
        _monitorOnline = online;
        _settings = settings;
        UpdateScheduleChecks();
        if (!_testRunning) UpdateStatusText();
    }

    public void SetTestRunning(bool running, bool succeeded = false)
    {
        _testRunning = running;
        if (running)
        {
            if (_trayStatusItem is not null) _trayStatusItem.Header = "Monitor: running a speed test…";
            if (_trayIcon is not null) _trayIcon.ToolTipText = "ISPvu — speed test in progress";
            return;
        }

        if (succeeded)
        {
            if (_trayStatusItem is not null) _trayStatusItem.Header = "Monitor: test complete";
            if (_trayIcon is not null) _trayIcon.ToolTipText = "ISPvu — speed test complete";
        }
        else
        {
            UpdateStatusText();
        }
    }

    private void UpdateStatusText()
    {
        if (!_monitorOnline)
        {
            if (_trayStatusItem is not null) _trayStatusItem.Header = "Monitor: needs attention";
            if (_trayIcon is not null) _trayIcon.ToolTipText = "ISPvu — local monitor needs attention";
            return;
        }

        if (!_settings.AutomaticMonitoring)
        {
            if (_trayStatusItem is not null) _trayStatusItem.Header = "Monitor: active · manual tests only";
            if (_trayIcon is not null) _trayIcon.ToolTipText = "ISPvu — manual speed tests only";
            return;
        }

        var cadence = FormatCadence(_settings.IntervalMinutes);
        if (_trayStatusItem is not null) _trayStatusItem.Header = $"Monitor: active · every {cadence}";
        if (_trayIcon is not null) _trayIcon.ToolTipText = $"ISPvu — testing every {cadence}";
    }

    private void UpdateScheduleChecks()
    {
        if (_scheduleOffItem is not null) _scheduleOffItem.IsChecked = !_settings.AutomaticMonitoring;
        if (_schedule15Item is not null) _schedule15Item.IsChecked = _settings.AutomaticMonitoring && _settings.IntervalMinutes == 15;
        if (_schedule30Item is not null) _schedule30Item.IsChecked = _settings.AutomaticMonitoring && _settings.IntervalMinutes == 30;
        if (_schedule60Item is not null) _schedule60Item.IsChecked = _settings.AutomaticMonitoring && _settings.IntervalMinutes == 60;
        if (_schedule120Item is not null) _schedule120Item.IsChecked = _settings.AutomaticMonitoring && _settings.IntervalMinutes == 120;
        if (_schedule240Item is not null) _schedule240Item.IsChecked = _settings.AutomaticMonitoring && _settings.IntervalMinutes == 240;
        if (_schedule360Item is not null) _schedule360Item.IsChecked = _settings.AutomaticMonitoring && _settings.IntervalMinutes == 360;
    }

    private static string FormatCadence(int minutes) => minutes switch
    {
        60 => "1 hour",
        120 => "2 hours",
        240 => "4 hours",
        360 => "6 hours",
        _ => $"{minutes} minutes"
    };

    private void TrayIcon_Clicked(object? sender, EventArgs e) => ShowMainWindow();

    private void OpenDashboard_Click(object? sender, EventArgs e) => ShowMainWindow();

    private async void RunSpeedTest_Click(object? sender, EventArgs e)
    {
        if (_mainWindow is not null) await _mainWindow.RunSpeedTestAsync();
    }

    private async Task SetScheduleAsync(int? intervalMinutes)
    {
        if (_mainWindow is not null) await _mainWindow.SetAutomaticScheduleAsync(intervalMinutes);
    }

    private async void ScheduleOff_Click(object? sender, EventArgs e) => await SetScheduleAsync(null);
    private async void Schedule15_Click(object? sender, EventArgs e) => await SetScheduleAsync(15);
    private async void Schedule30_Click(object? sender, EventArgs e) => await SetScheduleAsync(30);
    private async void Schedule60_Click(object? sender, EventArgs e) => await SetScheduleAsync(60);
    private async void Schedule120_Click(object? sender, EventArgs e) => await SetScheduleAsync(120);
    private async void Schedule240_Click(object? sender, EventArgs e) => await SetScheduleAsync(240);
    private async void Schedule360_Click(object? sender, EventArgs e) => await SetScheduleAsync(360);

    private void Exit_Click(object? sender, EventArgs e)
    {
        if (_trayIcon is not null)
        {
            _trayIcon.IsVisible = false;
            _trayIcon.Dispose();
        }
        _mainWindow?.ExitApplication();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}
