namespace Identity.Workers;

/// <summary>
/// Process heartbeat. OTP outbox publishing and delivery consumption run as separate hosted services.
/// </summary>
public sealed class WorkerHost(ILogger<WorkerHost> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Identity worker host started. OTP outbox publisher and delivery consumer are registered.");

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
