using Identity.Application.Abstractions.Email;
using Identity.Application.Otp;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Email;

/// <summary>
/// Application-facing email port implementation.
/// Delegates to a concrete sender chosen by <see cref="EmailSenderFactory"/> from <c>Email:Provider</c>.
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
        _inner = EmailSenderFactory.Create(options.Value, development, logOnly, smtp);
    }

    public Task SendAsync(EmailMessageDto message, CancellationToken cancellationToken) =>
        _inner.SendAsync(message, cancellationToken);
}
