using Microsoft.Extensions.Options;

namespace Identity.Application.Otp;

public sealed class OtpOptionsValidator : IValidateOptions<OtpOptions>
{
    public ValidateOptionsResult Validate(string? name, OtpOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var errors = new List<string>();

        if (options.Length < OtpOptions.MinLength || options.Length > OtpOptions.MaxLength)
        {
            errors.Add($"Otp:Length must be between {OtpOptions.MinLength} and {OtpOptions.MaxLength}.");
        }

        if (options.LifetimeSeconds < OtpOptions.MinLifetimeSeconds || options.LifetimeSeconds > OtpOptions.MaxLifetimeSeconds)
        {
            errors.Add($"Otp:LifetimeSeconds must be between {OtpOptions.MinLifetimeSeconds} and {OtpOptions.MaxLifetimeSeconds}.");
        }

        if (options.MaxVerificationAttempts < OtpOptions.MinAttempts || options.MaxVerificationAttempts > OtpOptions.MaxAttempts)
        {
            errors.Add($"Otp:MaxVerificationAttempts must be between {OtpOptions.MinAttempts} and {OtpOptions.MaxAttempts}.");
        }

        if (options.ResendCooldownSeconds is < 1 or > 3600)
        {
            errors.Add("Otp:ResendCooldownSeconds must be between 1 and 3600.");
        }

        if (options.MaxRequestsPerWindow is < 1 or > 100)
        {
            errors.Add("Otp:MaxRequestsPerWindow must be between 1 and 100.");
        }

        if (options.RequestWindowSeconds is < 60 or > 86_400)
        {
            errors.Add("Otp:RequestWindowSeconds must be between 60 and 86400.");
        }

        if (options.MaxRequestsPerIpPerWindow is < 1 or > 1000)
        {
            errors.Add("Otp:MaxRequestsPerIpPerWindow must be between 1 and 1000.");
        }

        if (options.IpRequestWindowSeconds is < 60 or > 86_400)
        {
            errors.Add("Otp:IpRequestWindowSeconds must be between 60 and 86400.");
        }

        if (options.MaxVerifyPerIpPerWindow is < 1 or > 1000)
        {
            errors.Add("Otp:MaxVerifyPerIpPerWindow must be between 1 and 1000.");
        }

        if (options.VerifyWindowSeconds is < 60 or > 86_400)
        {
            errors.Add("Otp:VerifyWindowSeconds must be between 60 and 86400.");
        }

        if (options.MaxDeliveryAttempts is < 1 or > 10)
        {
            errors.Add("Otp:MaxDeliveryAttempts must be between 1 and 10.");
        }

        if (options.RetentionDays is < 1 or > 365)
        {
            errors.Add("Otp:RetentionDays must be between 1 and 365.");
        }

        if (options.CleanupBatchSize is < 1 or > 10_000)
        {
            errors.Add("Otp:CleanupBatchSize must be between 1 and 10000.");
        }

        if (options.CleanupIntervalSeconds is < 60 or > 86_400)
        {
            errors.Add("Otp:CleanupIntervalSeconds must be between 60 and 86400.");
        }

        if (string.IsNullOrWhiteSpace(options.PayloadProtectionKey))
        {
            errors.Add("Otp:PayloadProtectionKey is required.");
        }
        else
        {
            try
            {
                var key = Convert.FromBase64String(options.PayloadProtectionKey);
                if (key.Length != 32)
                {
                    errors.Add("Otp:PayloadProtectionKey must be a base64-encoded 32-byte key.");
                }
            }
            catch (FormatException)
            {
                errors.Add("Otp:PayloadProtectionKey must be valid base64.");
            }
        }

        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }
}
