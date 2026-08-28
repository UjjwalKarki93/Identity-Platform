namespace Identity.Contracts.Otp;

public sealed record InvalidateOtpRequest(Guid ChallengeId);

public sealed record InvalidateOtpResponse(bool Succeeded, string Reason);
