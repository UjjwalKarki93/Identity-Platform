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

/// <summary>
/// Handles OTP request: rate limits, creates challenge, enqueues encrypted delivery payload to outbox.
/// Linkage: API endpoint → this handler → PostgreSQL + outbox → worker publishes RabbitMQ →
/// <see cref="Delivery.OtpDeliveryProcessor"/>.
/// </summary>
public sealed class RequestOtpHandler(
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
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly OtpOptions _options = options.Value;

    public async Task<RequestOtpResult> Handle(RequestOtpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var activity = OtpInstrumentation.ActivitySource.StartActivity("otp.request");
        activity?.SetTag("otp.purpose", command.Purpose.ToString());

        var purpose = command.Purpose.ToString();
        metrics.Request(purpose);

        var limit = await rateLimiter.TryConsumeRequestAsync(command.UserId, command.ClientIp, cancellationToken)
            .ConfigureAwait(false);
        if (!limit.IsAllowed)
        {
            logger.LogInformation(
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

        var now = clock.UtcNow;
        var target = await users.FindByIdAsync(command.UserId, cancellationToken).ConfigureAwait(false);

        if (target is null || !target.CanReceiveOtp)
        {
            // Equalize work with the success path: hashing is the expensive step.
            _ = hasher.Hash(generator.Generate(_options.Length));

            await audit.WriteAsync(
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
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            logger.LogInformation(
                "OTP request accepted. Event={Event} UserId={UserId} Purpose={Purpose} CorrelationId={CorrelationId}",
                OtpAuditEvents.Requested,
                command.UserId,
                purpose,
                command.CorrelationId);

            return new RequestOtpResult(Guid.NewGuid(), OtpResponseMessages.GenericAccepted);
        }

        var policy = new OtpPolicy(_options.Length, _options.Lifetime, _options.MaxVerificationAttempts);
        var pending = await challenges.GetPendingAsync(command.UserId, command.Purpose, cancellationToken)
            .ConfigureAwait(false);
        foreach (var existing in pending)
        {
            existing.Invalidate(now);
        }

        var code = generator.Generate(_options.Length);
        var hash = hasher.Hash(code);
        var challenge = OtpChallenge.Create(command.UserId, command.Purpose, hash, now, policy);
        await challenges.AddAsync(challenge, cancellationToken).ConfigureAwait(false);

        var payload = new OtpDeliveryPayloadDto(
            challenge.Id,
            challenge.UserId,
            purpose,
            target.Email,
            protector.Protect(code));

        await outbox.AddAsync(
                new OutboxEnvelope(
                    Guid.NewGuid(),
                    OtpMessageTypes.DeliveryRequested,
                    JsonSerializer.Serialize(payload, JsonOptions),
                    now,
                    now),
                cancellationToken)
            .ConfigureAwait(false);

        await audit.WriteAsync(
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

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        logger.LogInformation(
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
