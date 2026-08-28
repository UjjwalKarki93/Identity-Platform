using Identity.Application.Abstractions.Time;
using Identity.Domain.Users;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api;

/// <summary>
/// Development-only users so Swagger Try it out can send an OTP to YOPmail.
/// </summary>
internal sealed class DevelopmentIdentitySeeder : IHostedService
{
    public static readonly Guid DocumentedUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SwaggerExampleUserId = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6");

    public const string DocumentedUserEmail = "identity-otp-dev@yopmail.com";
    public const string SwaggerExampleUserEmail = "identity-otp-swagger@yopmail.com";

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
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var now = clock.UtcNow;

        await EnsureUserAsync(db, DocumentedUserId, DocumentedUserEmail, now, cancellationToken).ConfigureAwait(false);
        await EnsureUserAsync(db, SwaggerExampleUserId, SwaggerExampleUserEmail, now, cancellationToken)
            .ConfigureAwait(false);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task EnsureUserAsync(
        AppDbContext db,
        Guid id,
        string email,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            var emailTaken = await db.Users
                .AnyAsync(existing => existing.Email == email, cancellationToken)
                .ConfigureAwait(false);
            if (emailTaken)
            {
                _logger.LogWarning(
                    "Skipped seeding development OTP user because the email is already used. Event={Event} UserId={UserId}",
                    "DevelopmentUserSeedSkipped",
                    id);
                return;
            }

            db.Users.Add(User.Create(id, email, now));
            _logger.LogInformation(
                "Seeded development OTP user. Event={Event} UserId={UserId}",
                "DevelopmentUserSeeded",
                id);
            return;
        }

        if (string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var conflict = await db.Users
            .AnyAsync(existing => existing.Id != id && existing.Email == email, cancellationToken)
            .ConfigureAwait(false);
        if (conflict)
        {
            _logger.LogWarning(
                "Skipped updating development OTP user email because the email is already used. Event={Event} UserId={UserId}",
                "DevelopmentUserEmailUpdateSkipped",
                id);
            return;
        }

        user.ChangeEmail(email, now);
        _logger.LogInformation(
            "Updated development OTP user email. Event={Event} UserId={UserId}",
            "DevelopmentUserEmailUpdated",
            id);
    }
}
