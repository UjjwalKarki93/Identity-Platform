namespace Identity.Domain.Otp;

public sealed class OtpChallenge
{
    private OtpChallenge()
    {
        // EF Core
    }

    private OtpChallenge(
        Guid id,
        Guid userId,
        OtpPurpose purpose,
        string codeHash,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt,
        int maxAttempts)
    {
        Id = id;
        UserId = userId;
        Purpose = purpose;
        CodeHash = codeHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        MaxAttempts = maxAttempts;
        FailedAttempts = 0;
        Status = OtpStatus.Pending;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public OtpPurpose Purpose { get; private set; }

    public string CodeHash { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? ConsumedAt { get; private set; }

    public DateTimeOffset? InvalidatedAt { get; private set; }

    public int FailedAttempts { get; private set; }

    public int MaxAttempts { get; private set; }

    public OtpStatus Status { get; private set; }

    /// <summary>
    /// Optimistic concurrency token mapped to PostgreSQL xmin.
    /// </summary>
    public uint RowVersion { get; private set; }

    public static OtpChallenge Create(
        Guid userId,
        OtpPurpose purpose,
        string codeHash,
        DateTimeOffset createdAt,
        OtpPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        }

        if (!Enum.IsDefined(purpose))
        {
            throw new ArgumentOutOfRangeException(nameof(purpose));
        }

        if (string.IsNullOrWhiteSpace(codeHash))
        {
            throw new ArgumentException("OTP hash is required.", nameof(codeHash));
        }

        var expiresAt = createdAt.Add(policy.Lifetime);
        if (expiresAt <= createdAt)
        {
            throw new ArgumentException("Expiration must be after creation.", nameof(createdAt));
        }

        return new OtpChallenge(
            Guid.NewGuid(),
            userId,
            purpose,
            codeHash,
            createdAt,
            expiresAt,
            policy.MaxVerificationAttempts);
    }

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    public bool IsPending => Status == OtpStatus.Pending;

    public bool HasAttemptsRemaining() => FailedAttempts < MaxAttempts;

    public void EnsureVerifiable(DateTimeOffset now)
    {
        switch (Status)
        {
            case OtpStatus.Consumed:
                throw new OtpAlreadyConsumedException();
            case OtpStatus.Locked:
                throw new OtpLockedException();
            case OtpStatus.Invalidated:
                throw new OtpInvalidatedException();
            case OtpStatus.Expired:
                throw new OtpExpiredException();
            case OtpStatus.Pending:
                break;
            default:
                throw new OtpNotPendingException();
        }

        if (IsExpired(now))
        {
            MarkExpired();
            throw new OtpExpiredException();
        }

        if (!HasAttemptsRemaining())
        {
            Status = OtpStatus.Locked;
            throw new OtpLockedException();
        }
    }

    public void RegisterFailedAttempt()
    {
        if (Status != OtpStatus.Pending)
        {
            return;
        }

        FailedAttempts++;

        if (FailedAttempts >= MaxAttempts)
        {
            Status = OtpStatus.Locked;
        }
    }

    public void MarkExpired()
    {
        if (Status == OtpStatus.Pending)
        {
            Status = OtpStatus.Expired;
        }
    }

    public void Consume(DateTimeOffset now)
    {
        EnsureVerifiable(now);

        Status = OtpStatus.Consumed;
        ConsumedAt = now;
    }

    public void Invalidate(DateTimeOffset now)
    {
        if (Status is OtpStatus.Consumed or OtpStatus.Invalidated)
        {
            return;
        }

        Status = OtpStatus.Invalidated;
        InvalidatedAt = now;
    }
}
