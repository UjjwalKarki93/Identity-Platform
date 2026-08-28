namespace Identity.Application.Otp;

using Identity.Application.Common;

/// <summary>
/// Email delivery configuration bound from the <c>Email</c> configuration section.
/// Consumed by Infrastructure senders (MailKit SMTP) and validated at startup.
/// </summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";
    public const string DevelopmentProvider = "Development";
    public const string LogOnlyProvider = "LogOnly";
    public const string SmtpProvider = "Smtp";
    public const string BrevoProvider = "Brevo";
    public const string AmazonSesProvider = "AmazonSes";
    public const string ResendProvider = "Resend";

    public string Provider { get; set; } = DevelopmentProvider;

    public string FromAddress { get; set; } = "noreply@localhost";

    public string FromName { get; set; } = "Identity Platform";

    /// <summary>
    /// When true, the Development provider writes the OTP to a local inbox file.
    /// Rejected at startup when the environment is Production.
    /// </summary>
    public bool AllowPlaintextDevInbox { get; set; }

    public string DevInboxPath { get; set; } = "otp-dev-inbox";

    public SmtpOptionsDto Smtp { get; set; } = new();

    public static bool IsKnownProvider(string provider) =>
        string.Equals(provider, DevelopmentProvider, StringComparison.OrdinalIgnoreCase)
        || string.Equals(provider, LogOnlyProvider, StringComparison.OrdinalIgnoreCase)
        || IsSmtpCompatible(provider);

    /// <summary>
    /// Vendors that share the MailKit SMTP adapter (Brevo, Amazon SES SMTP, Resend SMTP, etc.).
    /// Native HTTP/SDK senders can be added later without changing application use cases.
    /// </summary>
    public static bool IsSmtpCompatible(string provider) =>
        string.Equals(provider, SmtpProvider, StringComparison.OrdinalIgnoreCase)
        || string.Equals(provider, BrevoProvider, StringComparison.OrdinalIgnoreCase)
        || string.Equals(provider, AmazonSesProvider, StringComparison.OrdinalIgnoreCase)
        || string.Equals(provider, ResendProvider, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// SMTP connection settings for MailKit (<see cref="Infrastructure.Email.SmtpEmailSender"/>).
/// </summary>
public sealed class SmtpOptionsDto : DtoBase
{
    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public string UserName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public bool UseStartTls { get; set; } = true;
}
