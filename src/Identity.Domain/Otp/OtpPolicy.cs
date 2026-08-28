namespace Identity.Domain.Otp;

/// <summary>
/// Domain policy values supplied by the application from configuration.
/// </summary>
public sealed class OtpPolicy
{
    public OtpPolicy(int codeLength, TimeSpan lifetime, int maxVerificationAttempts)
    {
        if (codeLength < 6 || codeLength > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(codeLength), "OTP length must be between 6 and 10.");
        }

        if (lifetime < TimeSpan.FromSeconds(30) || lifetime > TimeSpan.FromHours(1))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime), "OTP lifetime must be between 30 seconds and 1 hour.");
        }

        if (maxVerificationAttempts is < 1 or > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(maxVerificationAttempts));
        }

        CodeLength = codeLength;
        Lifetime = lifetime;
        MaxVerificationAttempts = maxVerificationAttempts;
    }

    public int CodeLength { get; }

    public TimeSpan Lifetime { get; }

    public int MaxVerificationAttempts { get; }
}
