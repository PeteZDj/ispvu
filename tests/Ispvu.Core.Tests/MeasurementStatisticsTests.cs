using Ispvu.Core;

namespace Ispvu.Core.Tests;

public sealed class MeasurementStatisticsTests
{
    [Fact]
    public void Percentile_InterpolatesMedian()
    {
        var median = MeasurementStatistics.Percentile([10, 20, 30, 40], 0.5);
        Assert.Equal(25, median);
    }

    [Fact]
    public void Summary_SeparatesFailuresAndTargetCompliance()
    {
        var now = DateTimeOffset.UtcNow;
        var results = new[]
        {
            Result(now.AddHours(-2), 90, true),
            Result(now.AddHours(-1), 70, true),
            Result(now, 0, false)
        };

        var summary = MeasurementStatistics.Summarize(results, new NetworkPlan(DownloadMbps: 100, PerformanceTargetPercent: 80));

        Assert.Equal(3, summary.TotalTests);
        Assert.Equal(2, summary.SuccessfulTests);
        Assert.Equal(80, summary.AverageDownloadMbps);
        Assert.Equal(66.7, summary.SampledAvailabilityPercent);
        Assert.Equal(50, summary.MeetingTargetPercent);
    }

    [Fact]
    public void Summary_IsSafeForEmptyHistory()
    {
        var summary = MeasurementStatistics.Summarize([]);
        Assert.Equal(0, summary.TotalTests);
        Assert.Null(summary.Latest);
        Assert.Equal(0, summary.AverageDownloadMbps);
    }

    private static SpeedTestResult Result(DateTimeOffset at, double download, bool success) => new(
        Guid.NewGuid(), at, download, 10, 20, 2, success ? 0 : 100, success,
        "Test", "Local", 1_000, "Ethernet", "1.0", []);
}
