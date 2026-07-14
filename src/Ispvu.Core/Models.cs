namespace Ispvu.Core;

public sealed record NetworkPlan(
    string IspName = "My ISP",
    string PlanName = "Home Internet",
    double DownloadMbps = 100,
    double UploadMbps = 20,
    decimal MonthlyPrice = 0,
    string Currency = "USD",
    double PerformanceTargetPercent = 80);

public sealed record MeasurementSettings(
    int IntervalMinutes = 60,
    int DownloadBytes = 10_000_000,
    int UploadBytes = 2_000_000,
    bool AutomaticMonitoring = true,
    bool ProbeServices = true,
    NetworkPlan? Plan = null)
{
    public NetworkPlan EffectivePlan => Plan ?? new NetworkPlan();
}

public sealed record EndpointProbe(
    string Name,
    string Category,
    string Url,
    bool Reachable,
    double LatencyMs,
    int? StatusCode,
    string? Error = null);

public sealed record SpeedTestResult(
    Guid Id,
    DateTimeOffset Timestamp,
    double DownloadMbps,
    double UploadMbps,
    double LatencyMs,
    double JitterMs,
    double PacketLossPercent,
    bool Success,
    string Endpoint,
    string EndpointRegion,
    long BytesUsed,
    string NetworkType,
    string ClientVersion,
    IReadOnlyList<EndpointProbe> Probes,
    string? Error = null,
    string? PreviousHash = null,
    string? RecordHash = null)
{
    public double PlanPerformancePercent(double planMbps) =>
        planMbps <= 0 ? 0 : Math.Round(DownloadMbps / planMbps * 100, 1);
}

public sealed record DashboardSummary(
    int TotalTests,
    int SuccessfulTests,
    double AverageDownloadMbps,
    double MedianDownloadMbps,
    double AverageUploadMbps,
    double AverageLatencyMs,
    double AverageJitterMs,
    double SampledAvailabilityPercent,
    double MeetingTargetPercent,
    DateTimeOffset? LastTestAt,
    SpeedTestResult? Latest);

public sealed record RunTestRequest(
    int? DownloadBytes = null,
    int? UploadBytes = null,
    bool ProbeServices = true);

