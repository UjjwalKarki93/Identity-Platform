using Identity.Domain.Otp;

namespace Identity.Application.Abstractions.Persistence;

public interface IOtpChallengeRepository
{
    Task AddAsync(OtpChallenge challenge, CancellationToken cancellationToken);

    Task<OtpChallenge?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<OtpChallenge>> GetPendingAsync(
        Guid userId,
        OtpPurpose purpose,
        CancellationToken cancellationToken);

    Task<int> DeleteRetainedAsync(
        DateTimeOffset cutoff,
        int batchSize,
        CancellationToken cancellationToken);
}
