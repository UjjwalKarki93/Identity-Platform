using System.Diagnostics;
using System.Text.Json;
using Identity.Application.Abstractions.Audit;
using Identity.Application.Abstractions.Email;
using Identity.Application.Abstractions.Messaging;
using Identity.Application.Abstractions.Persistence;
using Identity.Application.Abstractions.Security;
using Identity.Application.Abstractions.Time;
using Identity.Domain.Otp;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Otp.Delivery;

/// <summary>
/// Worker use case: decrypt outbox payload and send OTP email.
/// Linkage: RabbitMQ <c>OtpDeliveryConsumer</c> → this processor → <c>IEmailSender</c> (MailKit SMTP).
/// </summary>
public interface IOtpDeliveryProcessor
{
    Task ProcessAsync(string messageId, string payload, CancellationToken cancellationToken);
}

public sealed class OtpDeliveryProcessor : IOtpDeliveryProcessor
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly IDeliveryIdempotencyStore _idempotency;
    private readonly IOtpPayloadProtector _protector;
    private readonly IEmailSender _email;
    private readonly ISecurityAuditLogger _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly OtpMetrics _metrics;
    private readonly ILogger<OtpDeliveryProcessor> _logger;

    public OtpDeliveryProcessor(
        IDeliveryIdempotencyStore idempotency,
        IOtpPayloadProtector protector,
        IEmailSender email,
        ISecurityAuditLogger audit,
        IUnitOfWork unitOfWork,
        IClock clock,
        OtpMetrics metrics,
        ILogger<OtpDeliveryProcessor> logger)
    {
        _idempotency = idempotency;
        _protector = protector;
        _email = email;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task ProcessAsync(string messageId, string payload, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(payload);

        using var activity = OtpInstrumentation.ActivitySource.StartActivity("otp.delivery");
        if (!Guid.TryParse(messageId, out var id))
        {
            throw new InvalidOperationException("OTP delivery message id is invalid.");
        }

        activity?.SetTag("otp.message_id", messageId);

        var envelope = JsonSerializer.Deserialize<OtpDeliveryPayloadDto>(payload, JsonOptions)
            ?? throw new InvalidOperationException("OTP delivery payload is invalid.");

        activity?.SetTag("otp.challenge_id", envelope.ChallengeId.ToString());
        activity?.SetTag("otp.purpose", envelope.Purpose);

        var claimed = await _idempotency.TryClaimAsync(id, cancellationToken).ConfigureAwait(false);
        if (!claimed)
        {
            _logger.LogInformation(
                "OTP delivery skipped as duplicate. Event={Event} MessageId={MessageId} ChallengeId={ChallengeId}",
                "OtpDeliveryDuplicate",
                id,
                envelope.ChallengeId);
            return;
        }

        try
        {
            var code = _protector.Unprotect(envelope.ProtectedCode);
            var notification = OtpEmailComposer.Compose(envelope.Destination, code);
            await _email.SendAsync(ToEmailMessage(notification), cancellationToken).ConfigureAwait(false);

            if (Enum.TryParse<OtpPurpose>(envelope.Purpose, ignoreCase: true, out var purpose))
            {
                await _audit.WriteAsync(
                        new SecurityAuditEvent(
                            OtpAuditEvents.Delivered,
                            _clock.UtcNow,
                            envelope.ChallengeId,
                            envelope.UserId,
                            purpose,
                            Result: "delivered",
                            CorrelationId: id.ToString()),
                        cancellationToken)
                    .ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }

            _metrics.DeliverySucceeded();
            _logger.LogInformation(
                "OTP delivery succeeded. Event={Event} MessageId={MessageId} ChallengeId={ChallengeId} Purpose={Purpose}",
                OtpAuditEvents.Delivered,
                id,
                envelope.ChallengeId,
                envelope.Purpose);
            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (Exception)
        {
            await _idempotency.ReleaseAsync(id, cancellationToken).ConfigureAwait(false);
            _metrics.DeliveryFailed();
            _logger.LogWarning(
                "OTP delivery failed. Event={Event} MessageId={MessageId} ChallengeId={ChallengeId} Purpose={Purpose}",
                OtpAuditEvents.DeliveryFailed,
                id,
                envelope.ChallengeId,
                envelope.Purpose);
            throw;
        }
    }

    private static EmailMessageDto ToEmailMessage(OtpEmailNotificationDto notification) =>
        new(notification.To, notification.Subject, notification.PlainTextBody);
}
