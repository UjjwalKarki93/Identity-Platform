namespace Identity.Workers;

/// <summary>
/// Keeps the worker process alive. Business consumers are not registered in this phase.
/// </summary>
public sealed class WorkerHost(ILogger<WorkerHost> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Identity worker host started. No application queues are consumed yet.");

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
