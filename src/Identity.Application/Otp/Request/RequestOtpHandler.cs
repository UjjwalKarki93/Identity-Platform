using System.Diagnostics;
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

namespace Identity.Application.Otp.Request;

public sealed class RequestOtpHandler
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
    private readonly ILogger<RequestOtpHandler> _logger;

    public RequestOtpHandler(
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
        ILogger<RequestOtpHandler> logger)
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

    public async Task<RequestOtpResult> Handle(RequestOtpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var activity = OtpInstrumentation.ActivitySource.StartActivity("otp.request");
        activity?.SetTag("otp.purpose", command.Purpose.ToString());

        var purpose = command.Purpose.ToString();
        _metrics.Request(purpose);

        var limit = await _rateLimiter.TryConsumeRequestAsync(command.UserId, command.ClientIp, cancellationToken)
            .ConfigureAwait(false);
        if (!limit.IsAllowed)
        {
            _logger.LogInformation(
                "OTP request rate limited. Event={Event} UserId={UserId} Purpose={Purpose} CorrelationId={CorrelationId}",
                "OtpRequestRateLimited",
                command.UserId,
                purpose,
                command.CorrelationId);

            throw new OtpApplicationException(
                OtpErrorCodes.RateLimited,
                "Too many OTP requests. Try again later.",
                limit.RetryAfter);
        }

        var now = _clock.UtcNow;
        var target = await _users.FindByIdAsync(command.UserId, cancellationToken).ConfigureAwait(false);

        if (target is null || !target.CanReceiveOtp)
        {
            // Equalize work with the success path: hashing is the expensive step.
            _ = _hasher.Hash(_generator.Generate(_options.Length));

            await _audit.WriteAsync(
                    new SecurityAuditEvent(
                        OtpAuditEvents.Requested,
                        now,
                        ChallengeId: null,
                        command.UserId,
                        command.Purpose,
                        Result: "accepted",
                        command.CorrelationId),
                    cancellationToken)
                .ConfigureAwait(false);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            _logger.LogInformation(
                "OTP request accepted. Event={Event} UserId={UserId} Purpose={Purpose} CorrelationId={CorrelationId}",
                OtpAuditEvents.Requested,
                command.UserId,
                purpose,
                command.CorrelationId);

            return new RequestOtpResult(Guid.NewGuid(), OtpResponseMessages.GenericAccepted);
        }

        var policy = new OtpPolicy(_options.Length, _options.Lifetime, _options.MaxVerificationAttempts);
        var pending = await _challenges.GetPendingAsync(command.UserId, command.Purpose, cancellationToken)
            .ConfigureAwait(false);
        foreach (var existing in pending)
        {
            existing.Invalidate(now);
        }

        var code = _generator.Generate(_options.Length);
        var hash = _hasher.Hash(code);
        var challenge = OtpChallenge.Create(command.UserId, command.Purpose, hash, now, policy);
        await _challenges.AddAsync(challenge, cancellationToken).ConfigureAwait(false);

        var payload = new OtpDeliveryPayload(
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
                    OtpAuditEvents.Requested,
                    now,
                    challenge.Id,
                    command.UserId,
                    command.Purpose,
                    Result: "accepted",
                    command.CorrelationId),
                cancellationToken)
            .ConfigureAwait(false);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "OTP request accepted. Event={Event} ChallengeId={ChallengeId} UserId={UserId} Purpose={Purpose} CorrelationId={CorrelationId}",
            OtpAuditEvents.Requested,
            challenge.Id,
            command.UserId,
            purpose,
            command.CorrelationId);

        activity?.SetTag("otp.challenge_id", challenge.Id.ToString());
        activity?.SetStatus(ActivityStatusCode.Ok);
        return new RequestOtpResult(challenge.Id, OtpResponseMessages.GenericAccepted);
    }
}
