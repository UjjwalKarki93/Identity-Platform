using Identity.Application.Abstractions.Email;
using Identity.Application.Otp.Delivery;
using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Email;

/// <summary>
/// Sends multiple emails in sequence (e.g. SMTP + development file inbox).
/// Used when <c>Email:Provider=Development</c> and <c>Email:Smtp:Host</c> is configured.
/// </summary>
internal sealed class CompositeEmailSender : IEmailSender
{
    private readonly IEmailSender[] _senders;

    public CompositeEmailSender(params IEmailSender[] senders)
    {
        ArgumentNullException.ThrowIfNull(senders);
        _senders = senders;
    }

    public async Task SendAsync(EmailMessageDto message, CancellationToken cancellationToken)
    {
        foreach (var sender in _senders)
        {
            await sender.SendAsync(message, cancellationToken).ConfigureAwait(false);
        }
    }
}
