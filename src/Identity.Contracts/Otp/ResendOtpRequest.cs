namespace Identity.Contracts.Otp;

public sealed record ResendOtpRequest(Guid ChallengeId);

public sealed record ResendOtpResponse(Guid ChallengeId, string Message);
