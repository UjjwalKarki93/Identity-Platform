using System.Security.Cryptography;
using System.Text;
using Identity.Application.Abstractions.Caching;
using Identity.Application.Otp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Identity.Infrastructure.Caching;

public sealed class RedisOtpRateLimiter : IOtpRateLimiter
{
    private const string IncrementWindowScript = """
        local current = redis.call('INCR', KEYS[1])
        if current == 1 then
          redis.call('EXPIRE', KEYS[1], ARGV[1])
        end
        if current > tonumber(ARGV[2]) then
          return 0
        end
        return 1
        """;

    private readonly IConnectionMultiplexer _redis;
    private readonly OtpOptions _otp;
    private readonly RateLimitOptions _rateLimit;
    private readonly ILogger<RedisOtpRateLimiter> _logger;

    public RedisOtpRateLimiter(
        IConnectionMultiplexer redis,
        IOptions<OtpOptions> otpOptions,
        IOptions<RateLimitOptions> rateLimitOptions,
        ILogger<RedisOtpRateLimiter> logger)
    {
        _redis = redis;
        _otp = otpOptions.Value;
        _rateLimit = rateLimitOptions.Value;
        _logger = logger;
    }

    public async Task<RateLimitDecision> TryConsumeRequestAsync(
        Guid userId,
        string clientIp,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await TryIncrementAsync(
                $"otp:rl:user:{userId:D}",
                _otp.RequestWindowSeconds,
                _otp.MaxRequestsPerWindow,
                _otp.RequestWindow)
            .ConfigureAwait(false);
        if (!user.IsAllowed)
        {
            return user;
        }

        return await TryIncrementAsync(
                $"otp:rl:ip:{HashIp(clientIp)}",
                _otp.IpRequestWindowSeconds,
                _otp.MaxRequestsPerIpPerWindow,
                _otp.IpRequestWindow)
            .ConfigureAwait(false);
    }

    public Task<RateLimitDecision> TryConsumeResendAsync(
        Guid userId,
        string purpose,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return TrySetNxAsync(
            $"otp:cd:{userId:D}:{purpose}",
            _otp.ResendCooldownSeconds,
            _otp.ResendCooldown);
    }

    public Task<RateLimitDecision> TryConsumeVerifyAsync(string clientIp, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return TryIncrementAsync(
            $"otp:rl:verify-ip:{HashIp(clientIp)}",
            _otp.VerifyWindowSeconds,
            _otp.MaxVerifyPerIpPerWindow,
            _otp.VerifyWindow);
    }

    private async Task<RateLimitDecision> TryIncrementAsync(
        string key,
        int windowSeconds,
        int max,
        TimeSpan retryAfter)
    {
        try
        {
            var db = _redis.GetDatabase();
            var allowed = (int)await db.ScriptEvaluateAsync(
                    IncrementWindowScript,
                    new RedisKey[] { key },
                    new RedisValue[] { windowSeconds, max })
                .ConfigureAwait(false);

            return allowed == 1 ? RateLimitDecision.Allow() : RateLimitDecision.Deny(retryAfter);
        }
        catch (Exception ex) when (ex is RedisException or RedisTimeoutException or TimeoutException)
        {
            return HandleRedisFailure(ex, retryAfter);
        }
    }

    private async Task<RateLimitDecision> TrySetNxAsync(string key, int ttlSeconds, TimeSpan retryAfter)
    {
        try
        {
            var db = _redis.GetDatabase();
            var acquired = await db.StringSetAsync(key, "1", TimeSpan.FromSeconds(ttlSeconds), When.NotExists)
                .ConfigureAwait(false);
            if (acquired)
            {
                return RateLimitDecision.Allow();
            }

            var remaining = await db.KeyTimeToLiveAsync(key).ConfigureAwait(false);
            return RateLimitDecision.Deny(remaining ?? retryAfter);
        }
        catch (Exception ex) when (ex is RedisException or RedisTimeoutException or TimeoutException)
        {
            return HandleRedisFailure(ex, retryAfter);
        }
    }

    private RateLimitDecision HandleRedisFailure(Exception exception, TimeSpan retryAfter)
    {
        _logger.LogWarning(exception, "Redis rate limiter unavailable. FailClosed={FailClosed}", _rateLimit.FailClosed);

        return _rateLimit.FailClosed
            ? RateLimitDecision.Deny(retryAfter)
            : RateLimitDecision.Allow();
    }

    private static string HashIp(string clientIp)
    {
        var source = string.IsNullOrWhiteSpace(clientIp) ? "unknown" : clientIp.Trim();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(source));
        return Convert.ToHexString(hash);
    }
}
