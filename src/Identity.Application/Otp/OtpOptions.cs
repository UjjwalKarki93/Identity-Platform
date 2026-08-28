namespace Identity.Application.Otp;

public sealed class OtpOptions
{
    public const string SectionName = "Otp";

    public const int MinLength = 6;
    public const int MaxLength = 10;
    public const int MinLifetimeSeconds = 30;
    public const int MaxLifetimeSeconds = 3600;
    public const int MinAttempts = 1;
    public const int MaxAttempts = 20;

    public int Length { get; set; } = 6;

    public int LifetimeSeconds { get; set; } = 300;

    public int MaxVerificationAttempts { get; set; } = 5;

    public int ResendCooldownSeconds { get; set; } = 60;

    public int MaxRequestsPerWindow { get; set; } = 5;

    public int RequestWindowSeconds { get; set; } = 900;

    public int MaxRequestsPerIpPerWindow { get; set; } = 10;

    public int IpRequestWindowSeconds { get; set; } = 900;

    public int MaxVerifyPerIpPerWindow { get; set; } = 30;

    public int VerifyWindowSeconds { get; set; } = 900;

    public int MaxDeliveryAttempts { get; set; } = 3;

    public int RetentionDays { get; set; } = 30;

    public int CleanupBatchSize { get; set; } = 500;

    public int CleanupIntervalSeconds { get; set; } = 3600;

    /// <summary>
    /// Base64-encoded 32-byte AES-GCM key used to protect OTP plaintext in outbox payloads.
    /// Required. Do not commit production values.
    /// </summary>
    public string PayloadProtectionKey { get; set; } = string.Empty;

    public TimeSpan Lifetime => TimeSpan.FromSeconds(LifetimeSeconds);

    public TimeSpan ResendCooldown => TimeSpan.FromSeconds(ResendCooldownSeconds);

    public TimeSpan RequestWindow => TimeSpan.FromSeconds(RequestWindowSeconds);

    public TimeSpan IpRequestWindow => TimeSpan.FromSeconds(IpRequestWindowSeconds);

    public TimeSpan VerifyWindow => TimeSpan.FromSeconds(VerifyWindowSeconds);
}
