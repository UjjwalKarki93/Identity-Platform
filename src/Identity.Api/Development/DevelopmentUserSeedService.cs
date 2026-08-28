using Identity.Application.Abstractions.Time;
using Identity.Application.Development;
using Identity.Domain.Users;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Development;

/// <summary>
/// Ensures development OTP users exist in PostgreSQL.
/// Called by <see cref="DevelopmentIdentitySeeder"/> (API host) before any OTP request can target a real inbox.
/// </summary>
internal sealed class DevelopmentUserSeedService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly ILogger<DevelopmentUserSeedService> _logger;

    public DevelopmentUserSeedService(
        AppDbContext db,
        IClock clock,
        ILogger<DevelopmentUserSeedService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    public async Task SeedAllAsync(
        IReadOnlyList<DevelopmentUserSeedDto> seeds,
        CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        foreach (var seed in seeds)
        {
            await EnsureUserAsync(seed, now, cancellationToken).ConfigureAwait(false);
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureUserAsync(
        DevelopmentUserSeedDto seed,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .FirstOrDefaultAsync(existing => existing.Id == seed.Id, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            if (await EmailIsTakenAsync(seed.Email, excludeUserId: null, cancellationToken).ConfigureAwait(false))
            {
                _logger.LogWarning(
                    "Skipped seeding development OTP user because the email is already used. Event={Event} UserId={UserId} DisplayName={DisplayName}",
                    "DevelopmentUserSeedSkipped",
                    seed.Id,
                    seed.DisplayName);
                return;
            }

            _db.Users.Add(User.Create(seed.Id, seed.Email, now));
            _logger.LogInformation(
                "Seeded development OTP user. Event={Event} UserId={UserId} DisplayName={DisplayName}",
                "DevelopmentUserSeeded",
                seed.Id,
                seed.DisplayName);
            return;
        }

        if (string.Equals(user.Email, seed.Email, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (await EmailIsTakenAsync(seed.Email, seed.Id, cancellationToken).ConfigureAwait(false))
        {
            _logger.LogWarning(
                "Skipped updating development OTP user email because the email is already used. Event={Event} UserId={UserId} DisplayName={DisplayName}",
                "DevelopmentUserEmailUpdateSkipped",
                seed.Id,
                seed.DisplayName);
            return;
        }

        user.ChangeEmail(seed.Email, now);
        _logger.LogInformation(
            "Updated development OTP user email. Event={Event} UserId={UserId} DisplayName={DisplayName}",
            "DevelopmentUserEmailUpdated",
            seed.Id,
            seed.DisplayName);
    }

    private Task<bool> EmailIsTakenAsync(
        string email,
        Guid? excludeUserId,
        CancellationToken cancellationToken)
    {
        if (excludeUserId is null)
        {
            return _db.Users.AnyAsync(existing => existing.Email == email, cancellationToken);
        }

        var excluded = excludeUserId.Value;
        return _db.Users.AnyAsync(
            existing => existing.Email == email && existing.Id != excluded,
            cancellationToken);
    }
}
