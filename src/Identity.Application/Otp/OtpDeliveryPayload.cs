namespace Identity.Application.Otp;

public sealed record OtpDeliveryPayload(
    Guid ChallengeId,
    Guid UserId,
    string Purpose,
    string Destination,
    string ProtectedCode);
