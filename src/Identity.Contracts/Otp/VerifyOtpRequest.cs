namespace Identity.Contracts.Otp;

public sealed record VerifyOtpRequest(Guid ChallengeId, string Code);

public sealed record VerifyOtpResponse(bool Succeeded, string Reason);
