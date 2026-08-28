namespace Identity.Contracts.Otp;

/// <summary>
/// RabbitMQ payload for OTP delivery. <see cref="ProtectedCode"/> is AES-GCM ciphertext, never plaintext.
/// </summary>
public sealed record OtpDeliveryRequested(
    Guid MessageId,
    Guid ChallengeId,
    Guid UserId,
    string Purpose,
    string Destination,
    string ProtectedCode);
