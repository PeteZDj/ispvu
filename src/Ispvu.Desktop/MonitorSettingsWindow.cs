using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Ispvu.Core;

namespace Ispvu.Desktop;

internal sealed class MonitorSettingsWindow : Window
{
    public MonitorSettingsWindow(MeasurementSettings current)
    {
        Title = "Monitoring settings";
        Width = 420;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var plan = current.EffectivePlan;
        var provider = new TextBox { Text = plan.IspName, MaxLength = 80 };
        var download = Number((decimal)plan.DownloadMbps, 1, 100000);
        var target = Number((decimal)plan.PerformanceTargetPercent, 1, 100);
        var interval = Number(current.IntervalMinutes, 15, 1440);
        var automatic = new CheckBox { Content = "Run scheduled checks", IsChecked = current.AutomaticMonitoring };
        var form = new StackPanel { Margin = new Thickness(24), Spacing = 8 };
        form.Children.Add(new TextBlock { Text = "Monitoring settings", FontSize = 21 });
        Add("Internet provider", provider);
        Add("Download plan (Mbps)", download);
        Add("Performance target (%)", target);
        form.Children.Add(automatic);
        Add("Time between checks (minutes)", interval);
        var save = new Button { Content = "Save settings", HorizontalAlignment = HorizontalAlignment.Right };
        save.Click += (_, _) =>
        {
            if (download.Value == null || target.Value == null || interval.Value == null) return;
            Close(current with { AutomaticMonitoring = automatic.IsChecked == true, IntervalMinutes = (int)interval.Value,
                Plan = plan with { IspName = string.IsNullOrWhiteSpace(provider.Text) ? "My ISP" : provider.Text.Trim(),
                    DownloadMbps = (double)download.Value, PerformanceTargetPercent = (double)target.Value } });
        };
        form.Children.Add(save);
        Content = form;
        void Add(string label, Control control)
        {
            form.Children.Add(new TextBlock { Text = label });
            form.Children.Add(control);
        }
    }

    private static NumericUpDown Number(decimal value, decimal min, decimal max) =>
        new() { Minimum = min, Maximum = max, Value = Math.Clamp(value,min,max), Increment = 1 };
}
