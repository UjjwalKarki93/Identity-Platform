namespace Identity.Contracts.Otp;

public sealed record RequestOtpRequest(Guid UserId, OtpPurpose Purpose);

public sealed record RequestOtpResponse(Guid ChallengeId, string Message);
