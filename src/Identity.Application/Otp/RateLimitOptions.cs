namespace Identity.Application.Otp;

public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>
    /// When true, Redis failures deny OTP request/resend/verify rate-limit checks (fail-closed).
    /// When false, Redis failures allow the operation (fail-open). Default is fail-closed.
    /// </summary>
    public bool FailClosed { get; set; } = true;
}
