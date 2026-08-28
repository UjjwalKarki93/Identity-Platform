using Identity.Application.Abstractions.Persistence;
using Identity.Application.Abstractions.Time;
using Identity.Application.Otp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Persistence;

public sealed class OtpRetentionCleanupHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly OtpOptions _options;
    private readonly ILogger<OtpRetentionCleanupHostedService> _logger;

    public OtpRetentionCleanupHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<OtpOptions> options,
        ILogger<OtpRetentionCleanupHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "OTP retention cleanup started. RetentionDays={RetentionDays} IntervalSeconds={IntervalSeconds} BatchSize={BatchSize}",
            _options.RetentionDays,
            _options.CleanupIntervalSeconds,
            _options.CleanupBatchSize);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_options.CleanupIntervalSeconds));
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var clock = scope.ServiceProvider.GetRequiredService<IClock>();
                var repository = scope.ServiceProvider.GetRequiredService<IOtpChallengeRepository>();
                var cutoff = clock.UtcNow.AddDays(-_options.RetentionDays);
                var removed = await repository
                    .DeleteRetainedAsync(cutoff, _options.CleanupBatchSize, stoppingToken)
                    .ConfigureAwait(false);

                if (removed > 0)
                {
                    _logger.LogInformation(
                        "OTP retention cleanup deleted records. Event={Event} Removed={Removed}",
                        "OtpRetentionCleanup",
                        removed);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OTP retention cleanup failed.");
            }
        }
    }
}
