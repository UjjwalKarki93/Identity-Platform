using Identity.Application.Abstractions.Email;
using Identity.Application.Otp;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Email;

/// <summary>
/// Selects the configured IEmailSender implementation. Add Amazon SES / Resend HTTP
/// implementations later without changing application use cases.
/// </summary>
public sealed class ConfiguredEmailSender : IEmailSender
{
    private readonly IEmailSender _inner;

    public ConfiguredEmailSender(
        IOptions<EmailOptions> options,
        DevelopmentEmailSender development,
        LogOnlyEmailSender logOnly,
        SmtpEmailSender smtp)
    {
        var settings = options.Value;
        var provider = settings.Provider;
        if (string.Equals(provider, EmailOptions.DevelopmentProvider, StringComparison.OrdinalIgnoreCase))
        {
            _inner = string.IsNullOrWhiteSpace(settings.Smtp.Host)
                ? development
                : new CompositeEmailSender(smtp, development);
        }
        else if (string.Equals(provider, EmailOptions.LogOnlyProvider, StringComparison.OrdinalIgnoreCase))
        {
            _inner = logOnly;
        }
        else if (EmailOptions.IsSmtpCompatible(provider))
        {
            _inner = smtp;
        }
        else
        {
            throw new InvalidOperationException($"Unsupported Email:Provider '{provider}'.");
        }
    }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken) =>
        _inner.SendAsync(message, cancellationToken);
}
