using Identity.Application.Abstractions.Persistence;
using Identity.Domain.Otp;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Persistence.Repositories;

public sealed class OtpChallengeRepository : IOtpChallengeRepository
{
    private readonly Persistence.AppDbContext _db;

    public OtpChallengeRepository(Persistence.AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(OtpChallenge challenge, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(challenge);
        await _db.OtpChallenges.AddAsync(challenge, cancellationToken).ConfigureAwait(false);
    }

    public Task<OtpChallenge?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _db.OtpChallenges.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<OtpChallenge>> GetPendingAsync(
        Guid userId,
        OtpPurpose purpose,
        CancellationToken cancellationToken)
    {
        return await _db.OtpChallenges
            .Where(x => x.UserId == userId && x.Purpose == purpose && x.Status == OtpStatus.Pending)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<int> DeleteRetainedAsync(
        DateTimeOffset cutoff,
        int batchSize,
        CancellationToken cancellationToken)
    {
        var stale = await _db.OtpChallenges
            .Where(x => x.CreatedAt < cutoff)
            .OrderBy(x => x.CreatedAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (stale.Count == 0)
        {
            return 0;
        }

        _db.OtpChallenges.RemoveRange(stale);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return stale.Count;
    }
}
