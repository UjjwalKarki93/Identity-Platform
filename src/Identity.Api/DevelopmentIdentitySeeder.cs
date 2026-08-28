namespace Identity.Api;

using Identity.Api.Development;

/// <summary>
/// API startup hook that seeds development OTP users.
/// Linkage: Program.cs registers this hosted service → <see cref="DevelopmentUserSeedService"/> →
/// PostgreSQL users → later read by <c>RequestOtpHandler</c> via <c>IUserLookup</c>.
/// </summary>
internal sealed class DevelopmentIdentitySeeder : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<DevelopmentIdentitySeeder> _logger;

    public DevelopmentIdentitySeeder(
        IServiceScopeFactory scopeFactory,
        IHostEnvironment environment,
        ILogger<DevelopmentIdentitySeeder> logger)
    {
        _scopeFactory = scopeFactory;
        _environment = environment;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DevelopmentUserSeedService>();
        await seeder.SeedAllAsync(DevelopmentUserSeeds.All, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Development OTP user seeding completed. Event={Event} Count={Count}",
            "DevelopmentUserSeedingCompleted",
            DevelopmentUserSeeds.All.Count);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
