using Ispvu.Core;

namespace Ispvu.Agent;

internal sealed class TestCoordinator(SpeedTestEngine engine, MeasurementRepository repository)
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public bool IsRunning => _gate.CurrentCount == 0;

    public async Task<SpeedTestResult?> RunAsync(RunTestRequest? request = null, CancellationToken cancellationToken = default)
    {
        if (!await _gate.WaitAsync(0, cancellationToken)) return null;
        try
        {
            var saved = await repository.GetSettingsAsync(cancellationToken);
            var effective = saved with
            {
                DownloadBytes = request?.DownloadBytes ?? saved.DownloadBytes,
                UploadBytes = request?.UploadBytes ?? saved.UploadBytes,
                ProbeServices = request?.ProbeServices ?? saved.ProbeServices
            };
            var result = await engine.RunAsync(effective, cancellationToken);
            return await repository.AddAsync(result, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }
}

