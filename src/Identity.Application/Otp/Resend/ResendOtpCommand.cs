namespace Identity.Application.Otp.Resend;

public sealed record ResendOtpCommand(
    Guid ChallengeId,
    string ClientIp,
    string? CorrelationId);
