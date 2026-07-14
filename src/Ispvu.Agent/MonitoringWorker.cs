using Ispvu.Core;

namespace Ispvu.Agent;

internal sealed class MonitoringWorker(
    MeasurementRepository repository,
    TestCoordinator coordinator,
    ILogger<MonitoringWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await repository.InitializeAsync(stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            var settings = await repository.GetSettingsAsync(stoppingToken);
            var recent = await repository.GetRecentAsync(1, stoppingToken);
            var due = recent.Count == 0 || DateTimeOffset.UtcNow - recent[0].Timestamp >= TimeSpan.FromMinutes(settings.IntervalMinutes);
            if (settings.AutomaticMonitoring && due)
            {
                logger.LogInformation("Starting scheduled ISPvu measurement");
                await coordinator.RunAsync(new RunTestRequest(ProbeServices: settings.ProbeServices), stoppingToken);
            }
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}

