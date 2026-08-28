namespace Identity.Application.Abstractions.Caching;

public sealed record RateLimitDecision(bool IsAllowed, TimeSpan? RetryAfter)
{
    public static RateLimitDecision Allow() => new(true, null);

    public static RateLimitDecision Deny(TimeSpan retryAfter) => new(false, retryAfter);
}

public interface IOtpRateLimiter
{
    Task<RateLimitDecision> TryConsumeRequestAsync(
        Guid userId,
        string clientIp,
        CancellationToken cancellationToken);

    Task<RateLimitDecision> TryConsumeResendAsync(
        Guid userId,
        string purpose,
        CancellationToken cancellationToken);

    Task<RateLimitDecision> TryConsumeVerifyAsync(
        string clientIp,
        CancellationToken cancellationToken);
}
