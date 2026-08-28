namespace Identity.Application.Otp;

public static class OtpAuditEvents
{
    public const string Requested = "OtpRequested";
    public const string VerificationSucceeded = "OtpVerificationSucceeded";
    public const string VerificationFailed = "OtpVerificationFailed";
    public const string Locked = "OtpLocked";
    public const string Expired = "OtpExpired";
    public const string Invalidated = "OtpInvalidated";
    public const string Resent = "OtpResent";
    public const string Delivered = "OtpDelivered";
    public const string DeliveryFailed = "OtpDeliveryFailed";
}

public static class OtpFailureReasons
{
    public const string Invalid = "invalid";
    public const string Expired = "expired";
    public const string Locked = "locked";
    public const string Consumed = "consumed";
    public const string Invalidated = "invalidated";
}

public static class OtpResponseMessages
{
    public const string GenericAccepted = "If the request can be processed, an OTP will be sent.";
}

public static class OtpMessageTypes
{
    public const string DeliveryRequested = "otp.delivery.requested";
}

public static class OtpRoutingKeys
{
    public const string Delivery = "otp.delivery";
}

public sealed class OtpApplicationException : Exception
{
    public OtpApplicationException(string code, string message, TimeSpan? retryAfter = null)
        : base(message)
    {
        Code = code;
        RetryAfter = retryAfter;
    }

    public string Code { get; }

    public TimeSpan? RetryAfter { get; }
}

public static class OtpErrorCodes
{
    public const string RateLimited = "otp_rate_limited";
    public const string ResendTooSoon = "otp_resend_too_soon";
    public const string Validation = "otp_validation";
}

public sealed record RequestOtpResult(Guid ChallengeId, string Message);

public sealed record VerifyOtpResult(bool Succeeded, string Reason)
{
    public static VerifyOtpResult Success() => new(true, "verified");

    public static VerifyOtpResult Fail(string reason) => new(false, reason);
}

public sealed record ResendOtpResult(Guid ChallengeId, string Message);

public sealed record InvalidateOtpResult(bool Succeeded, string Reason);
