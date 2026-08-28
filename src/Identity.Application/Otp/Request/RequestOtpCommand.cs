using Identity.Domain.Otp;

namespace Identity.Application.Otp.Request;

public sealed record RequestOtpCommand(
    Guid UserId,
    OtpPurpose Purpose,
    string ClientIp,
    string? CorrelationId);
