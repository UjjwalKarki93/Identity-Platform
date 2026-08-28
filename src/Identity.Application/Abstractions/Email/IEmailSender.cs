namespace Identity.Application.Abstractions.Email;

public sealed record EmailMessage(string To, string Subject, string PlainTextBody);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
