namespace Identity.Application.Otp.Invalidate;

public sealed record InvalidateOtpCommand(
    Guid ChallengeId,
    string? CorrelationId);
