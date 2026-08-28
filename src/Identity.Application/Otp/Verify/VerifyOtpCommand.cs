namespace Identity.Application.Otp.Verify;

public sealed record VerifyOtpCommand(
    Guid ChallengeId,
    string Code,
    string ClientIp,
    string? CorrelationId);
