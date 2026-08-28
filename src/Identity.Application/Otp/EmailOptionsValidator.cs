using Microsoft.Extensions.Options;

namespace Identity.Application.Otp;

/// <summary>
/// Validates <see cref="EmailOptions"/> at startup before any OTP email is sent.
/// </summary>
public sealed class EmailOptionsValidator : IValidateOptions<EmailOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.FromAddress) || !options.FromAddress.Contains('@', StringComparison.Ordinal))
        {
            errors.Add("Email:FromAddress must be a valid email address.");
        }

        if (string.IsNullOrWhiteSpace(options.Provider) || !EmailOptions.IsKnownProvider(options.Provider))
        {
            errors.Add("Email:Provider must be Development, LogOnly, Smtp, Brevo, AmazonSes, or Resend.");
        }

        if (options.AllowPlaintextDevInbox && string.IsNullOrWhiteSpace(options.DevInboxPath))
        {
            errors.Add("Email:DevInboxPath is required when AllowPlaintextDevInbox is true.");
        }

        if (RequiresSmtp(options))
        {
            if (string.IsNullOrWhiteSpace(options.Smtp.Host))
            {
                errors.Add("Email:Smtp:Host is required when Email:Provider uses SMTP (Smtp, Brevo, AmazonSes, Resend).");
            }

            if (options.Smtp.Port is < 1 or > 65535)
            {
                errors.Add("Email:Smtp:Port must be a valid TCP port.");
            }
        }

        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }

    private static bool RequiresSmtp(EmailOptions options)
    {
        if (EmailOptions.IsSmtpCompatible(options.Provider))
        {
            return true;
        }

        return string.Equals(options.Provider, EmailOptions.DevelopmentProvider, StringComparison.OrdinalIgnoreCase)
               && !string.IsNullOrWhiteSpace(options.Smtp.Host);
    }
}
