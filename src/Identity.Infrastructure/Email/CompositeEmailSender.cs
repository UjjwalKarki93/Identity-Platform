using Identity.Application.Abstractions.Email;

namespace Identity.Infrastructure.Email;

internal sealed class CompositeEmailSender : IEmailSender
{
    private readonly IEmailSender[] _senders;

    public CompositeEmailSender(params IEmailSender[] senders)
    {
        ArgumentNullException.ThrowIfNull(senders);
        _senders = senders;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        foreach (var sender in _senders)
        {
            await sender.SendAsync(message, cancellationToken).ConfigureAwait(false);
        }
    }
}
