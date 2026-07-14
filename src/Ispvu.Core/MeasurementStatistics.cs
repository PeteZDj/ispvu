namespace Ispvu.Core;

public static class MeasurementStatistics
{
    public static DashboardSummary Summarize(
        IEnumerable<SpeedTestResult> source,
        NetworkPlan? plan = null)
    {
        var all = source.OrderBy(x => x.Timestamp).ToArray();
        var valid = all.Where(x => x.Success).ToArray();
        var effectivePlan = plan ?? new NetworkPlan();

        return new DashboardSummary(
            all.Length,
            valid.Length,
            Average(valid.Select(x => x.DownloadMbps)),
            Percentile(valid.Select(x => x.DownloadMbps), 0.5),
            Average(valid.Select(x => x.UploadMbps)),
            Average(valid.Select(x => x.LatencyMs)),
            Average(valid.Select(x => x.JitterMs)),
            all.Length == 0 ? 0 : Math.Round(valid.Length * 100d / all.Length, 1),
            valid.Length == 0 ? 0 : Math.Round(valid.Count(x => x.PlanPerformancePercent(effectivePlan.DownloadMbps) >= effectivePlan.PerformanceTargetPercent) * 100d / valid.Length, 1),
            all.LastOrDefault()?.Timestamp,
            all.LastOrDefault());
    }

    public static double Average(IEnumerable<double> values)
    {
        var finite = values.Where(double.IsFinite).ToArray();
        return finite.Length == 0 ? 0 : Math.Round(finite.Average(), 2);
    }

    public static double Percentile(IEnumerable<double> values, double percentile)
    {
        var sorted = values.Where(double.IsFinite).OrderBy(x => x).ToArray();
        if (sorted.Length == 0) return 0;
        percentile = Math.Clamp(percentile, 0, 1);
        var position = (sorted.Length - 1) * percentile;
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        if (lower == upper) return Math.Round(sorted[lower], 2);
        return Math.Round(sorted[lower] + ((sorted[upper] - sorted[lower]) * (position - lower)), 2);
    }
}

