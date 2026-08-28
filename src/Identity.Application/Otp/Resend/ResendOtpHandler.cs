using System.Text.Json;
using Identity.Application.Abstractions.Audit;
using Identity.Application.Abstractions.Caching;
using Identity.Application.Abstractions.Messaging;
using Identity.Application.Abstractions.Persistence;
using Identity.Application.Abstractions.Security;
using Identity.Application.Abstractions.Time;
using Identity.Domain.Otp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Application.Otp.Resend;

public sealed class ResendOtpHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IOtpGenerator _generator;
    private readonly IOtpHasher _hasher;
    private readonly IOtpPayloadProtector _protector;
    private readonly IOtpChallengeRepository _challenges;
    private readonly IUserLookup _users;
    private readonly IOutboxWriter _outbox;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IOtpRateLimiter _rateLimiter;
    private readonly ISecurityAuditLogger _audit;
    private readonly IClock _clock;
    private readonly OtpOptions _options;
    private readonly OtpMetrics _metrics;
    private readonly ILogger<ResendOtpHandler> _logger;

    public ResendOtpHandler(
        IOtpGenerator generator,
        IOtpHasher hasher,
        IOtpPayloadProtector protector,
        IOtpChallengeRepository challenges,
        IUserLookup users,
        IOutboxWriter outbox,
        IUnitOfWork unitOfWork,
        IOtpRateLimiter rateLimiter,
        ISecurityAuditLogger audit,
        IClock clock,
        IOptions<OtpOptions> options,
        OtpMetrics metrics,
        ILogger<ResendOtpHandler> logger)
    {
        _generator = generator;
        _hasher = hasher;
        _protector = protector;
        _challenges = challenges;
        _users = users;
        _outbox = outbox;
        _unitOfWork = unitOfWork;
        _rateLimiter = rateLimiter;
        _audit = audit;
        _clock = clock;
        _options = options.Value;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task<ResendOtpResult> Handle(ResendOtpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var activity = OtpInstrumentation.ActivitySource.StartActivity("otp.resend");
        activity?.SetTag("otp.challenge_id", command.ChallengeId.ToString());

        var previous = await _challenges.GetByIdAsync(command.ChallengeId, cancellationToken)
            .ConfigureAwait(false);
        if (previous is null)
        {
            return new ResendOtpResult(command.ChallengeId, OtpResponseMessages.GenericAccepted);
        }

        var purpose = previous.Purpose.ToString();
        _metrics.Resent(purpose);

        var requestLimit = await _rateLimiter
            .TryConsumeRequestAsync(previous.UserId, command.ClientIp, cancellationToken)
            .ConfigureAwait(false);
        if (!requestLimit.IsAllowed)
        {
            throw new OtpApplicationException(
                OtpErrorCodes.RateLimited,
                "Too many OTP requests. Try again later.",
                requestLimit.RetryAfter);
        }

        var cooldown = await _rateLimiter
            .TryConsumeResendAsync(previous.UserId, purpose, cancellationToken)
            .ConfigureAwait(false);
        if (!cooldown.IsAllowed)
        {
            throw new OtpApplicationException(
                OtpErrorCodes.ResendTooSoon,
                "An OTP was recently sent. Try again later.",
                cooldown.RetryAfter);
        }

        var now = _clock.UtcNow;
        var target = await _users.FindByIdAsync(previous.UserId, cancellationToken).ConfigureAwait(false);
        if (target is null || !target.CanReceiveOtp)
        {
            _ = _hasher.Hash(_generator.Generate(_options.Length));
            return new ResendOtpResult(Guid.NewGuid(), OtpResponseMessages.GenericAccepted);
        }

        previous.Invalidate(now);
        var siblings = await _challenges.GetPendingAsync(previous.UserId, previous.Purpose, cancellationToken)
            .ConfigureAwait(false);
        foreach (var sibling in siblings)
        {
            if (sibling.Id != previous.Id)
            {
                sibling.Invalidate(now);
            }
        }

        var policy = new OtpPolicy(_options.Length, _options.Lifetime, _options.MaxVerificationAttempts);
        var code = _generator.Generate(_options.Length);
        var challenge = OtpChallenge.Create(
            previous.UserId,
            previous.Purpose,
            _hasher.Hash(code),
            now,
            policy);
        await _challenges.AddAsync(challenge, cancellationToken).ConfigureAwait(false);

        var payload = new OtpDeliveryPayloadDto(
            challenge.Id,
            challenge.UserId,
            purpose,
            target.Email,
            _protector.Protect(code));

        await _outbox.AddAsync(
                new OutboxEnvelope(
                    Guid.NewGuid(),
                    OtpMessageTypes.DeliveryRequested,
                    JsonSerializer.Serialize(payload, JsonOptions),
                    now,
                    now),
                cancellationToken)
            .ConfigureAwait(false);

        await _audit.WriteAsync(
                new SecurityAuditEvent(
                    OtpAuditEvents.Resent,
                    now,
                    challenge.Id,
                    challenge.UserId,
                    challenge.Purpose,
                    Result: "accepted",
                    command.CorrelationId),
                cancellationToken)
            .ConfigureAwait(false);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "OTP resent. Event={Event} ChallengeId={ChallengeId} PreviousChallengeId={PreviousChallengeId} UserId={UserId} Purpose={Purpose} CorrelationId={CorrelationId}",
            OtpAuditEvents.Resent,
            challenge.Id,
            previous.Id,
            challenge.UserId,
            purpose,
            command.CorrelationId);

        return new ResendOtpResult(challenge.Id, OtpResponseMessages.GenericAccepted);
    }
}
