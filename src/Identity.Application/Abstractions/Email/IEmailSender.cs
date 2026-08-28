using Identity.Application.Common;

namespace Identity.Application.Abstractions.Email;

/// <summary>
/// Email content passed to <see cref="IEmailSender"/>.
/// Implemented in Infrastructure by MailKit SMTP, development inbox, and log-only senders.
/// </summary>
public sealed class EmailMessageDto : DtoBase
{
    public string To { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string PlainTextBody { get; set; } = string.Empty;

    public EmailMessageDto()
    {
    }

    public EmailMessageDto(string to, string subject, string plainTextBody)
    {
        To = to;
        Subject = subject;
        PlainTextBody = plainTextBody;
    }
}

/// <summary>
/// Port for sending OTP email. Consumed by <see cref="Otp.Delivery.OtpDeliveryProcessor"/>.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessageDto message, CancellationToken cancellationToken);
}
