using Identity.Application.Abstractions.Audit;
using Identity.Application.Abstractions.Caching;
using Identity.Application.Abstractions.Persistence;
using Identity.Application.Abstractions.Security;
using Identity.Application.Abstractions.Time;
using Identity.Domain.Otp;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Otp.Verify;

public sealed class VerifyOtpHandler
{
    private readonly IOtpChallengeRepository _challenges;
    private readonly IOtpHasher _hasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IOtpRateLimiter _rateLimiter;
    private readonly ISecurityAuditLogger _audit;
    private readonly IClock _clock;
    private readonly OtpMetrics _metrics;
    private readonly ILogger<VerifyOtpHandler> _logger;

    public VerifyOtpHandler(
        IOtpChallengeRepository challenges,
        IOtpHasher hasher,
        IUnitOfWork unitOfWork,
        IOtpRateLimiter rateLimiter,
        ISecurityAuditLogger audit,
        IClock clock,
        OtpMetrics metrics,
        ILogger<VerifyOtpHandler> logger)
    {
        _challenges = challenges;
        _hasher = hasher;
        _unitOfWork = unitOfWork;
        _rateLimiter = rateLimiter;
        _audit = audit;
        _clock = clock;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task<VerifyOtpResult> Handle(VerifyOtpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var activity = OtpInstrumentation.ActivitySource.StartActivity("otp.verify");
        activity?.SetTag("otp.challenge_id", command.ChallengeId.ToString());

        var limit = await _rateLimiter.TryConsumeVerifyAsync(command.ClientIp, cancellationToken)
            .ConfigureAwait(false);
        if (!limit.IsAllowed)
        {
            throw new OtpApplicationException(
                OtpErrorCodes.RateLimited,
                "Too many OTP verification attempts. Try again later.",
                limit.RetryAfter);
        }

        var challenge = await _challenges.GetByIdAsync(command.ChallengeId, cancellationToken)
            .ConfigureAwait(false);
        if (challenge is null)
        {
            _metrics.VerificationFailed("unknown", OtpFailureReasons.Invalid);
            return VerifyOtpResult.Fail(OtpFailureReasons.Invalid);
        }

        var purpose = challenge.Purpose.ToString();
        activity?.SetTag("otp.purpose", purpose);
        var now = _clock.UtcNow;

        try
        {
            challenge.EnsureVerifiable(now);
        }
        catch (OtpExpiredException)
        {
            return await FailAsync(challenge, OtpAuditEvents.Expired, OtpFailureReasons.Expired, now, command.CorrelationId, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OtpLockedException)
        {
            return await FailAsync(challenge, OtpAuditEvents.Locked, OtpFailureReasons.Locked, now, command.CorrelationId, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OtpAlreadyConsumedException)
        {
            return await FailAsync(challenge, OtpAuditEvents.VerificationFailed, OtpFailureReasons.Consumed, now, command.CorrelationId, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OtpInvalidatedException)
        {
            return await FailAsync(challenge, OtpAuditEvents.VerificationFailed, OtpFailureReasons.Invalidated, now, command.CorrelationId, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OtpDomainException)
        {
            return await FailAsync(challenge, OtpAuditEvents.VerificationFailed, OtpFailureReasons.Invalid, now, command.CorrelationId, cancellationToken)
                .ConfigureAwait(false);
        }

        if (!_hasher.Verify(command.Code, challenge.CodeHash))
        {
            challenge.RegisterFailedAttempt();
            var locked = challenge.Status == OtpStatus.Locked;
            var reason = locked ? OtpFailureReasons.Locked : OtpFailureReasons.Invalid;
            var eventName = locked ? OtpAuditEvents.Locked : OtpAuditEvents.VerificationFailed;

            if (locked)
            {
                _metrics.Locked(purpose);
            }

            return await FailAsync(challenge, eventName, reason, now, command.CorrelationId, cancellationToken)
                .ConfigureAwait(false);
        }

        try
        {
            challenge.Consume(now);
        }
        catch (OtpDomainException)
        {
            return await FailAsync(challenge, OtpAuditEvents.VerificationFailed, OtpFailureReasons.Invalid, now, command.CorrelationId, cancellationToken)
                .ConfigureAwait(false);
        }

        await _audit.WriteAsync(
                new SecurityAuditEvent(
                    OtpAuditEvents.VerificationSucceeded,
                    now,
                    challenge.Id,
                    challenge.UserId,
                    challenge.Purpose,
                    Result: "succeeded",
                    command.CorrelationId),
                cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OtpConcurrencyException)
        {
            _metrics.VerificationFailed(purpose, OtpFailureReasons.Consumed);
            return VerifyOtpResult.Fail(OtpFailureReasons.Consumed);
        }

        _metrics.VerificationSucceeded(purpose);
        _logger.LogInformation(
            "OTP verification succeeded. Event={Event} ChallengeId={ChallengeId} UserId={UserId} Purpose={Purpose} CorrelationId={CorrelationId}",
            OtpAuditEvents.VerificationSucceeded,
            challenge.Id,
            challenge.UserId,
            purpose,
            command.CorrelationId);

        return VerifyOtpResult.Success();
    }

    private async Task<VerifyOtpResult> FailAsync(
        OtpChallenge challenge,
        string eventName,
        string reason,
        DateTimeOffset now,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var purpose = challenge.Purpose.ToString();
        if (reason == OtpFailureReasons.Expired)
        {
            _metrics.Expired(purpose);
        }

        _metrics.VerificationFailed(purpose, reason);

        await _audit.WriteAsync(
                new SecurityAuditEvent(
                    eventName,
                    now,
                    challenge.Id,
                    challenge.UserId,
                    challenge.Purpose,
                    reason,
                    correlationId),
                cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OtpConcurrencyException)
        {
            return VerifyOtpResult.Fail(reason);
        }

        _logger.LogInformation(
            "OTP verification failed. Event={Event} ChallengeId={ChallengeId} UserId={UserId} Purpose={Purpose} Result={Result} CorrelationId={CorrelationId}",
            eventName,
            challenge.Id,
            challenge.UserId,
            purpose,
            reason,
            correlationId);

        return VerifyOtpResult.Fail(reason);
    }
}

public sealed class OtpConcurrencyException : Exception
{
    public OtpConcurrencyException()
        : base("The OTP challenge was modified concurrently.")
    {
    }

    public OtpConcurrencyException(Exception inner)
        : base("The OTP challenge was modified concurrently.", inner)
    {
    }
}
