using Identity.Application.Common;

namespace Identity.Application.Otp;

/// <summary>
/// Outbox/RabbitMQ payload for OTP email delivery (plaintext code is AES-GCM encrypted).
/// Serialized by <see cref="Request.RequestOtpHandler"/>; deserialized by <see cref="Delivery.OtpDeliveryProcessor"/>.
/// </summary>
public sealed class OtpDeliveryPayloadDto : DtoBase
{
    public Guid ChallengeId { get; set; }

    public Guid UserId { get; set; }

    public string Purpose { get; set; } = string.Empty;

    public string Destination { get; set; } = string.Empty;

    public string ProtectedCode { get; set; } = string.Empty;

    public OtpDeliveryPayloadDto()
    {
    }

    public OtpDeliveryPayloadDto(
        Guid challengeId,
        Guid userId,
        string purpose,
        string destination,
        string protectedCode)
    {
        ChallengeId = challengeId;
        UserId = userId;
        Purpose = purpose;
        Destination = destination;
        ProtectedCode = protectedCode;
    }
}
