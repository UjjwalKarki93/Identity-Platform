using Identity.Application.Common;

namespace Identity.Application.Otp.Delivery;

/// <summary>
/// Plain-text OTP email content passed to <c>IEmailSender</c>.
/// Built by <see cref="OtpEmailComposer"/> from the delivery outbox payload and decrypted code.
/// </summary>
public sealed class OtpEmailNotificationDto : DtoBase
{
    public string To { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string PlainTextBody { get; set; } = string.Empty;

    public OtpEmailNotificationDto()
    {
    }

    public OtpEmailNotificationDto(string to, string subject, string plainTextBody)
    {
        To = to;
        Subject = subject;
        PlainTextBody = plainTextBody;
    }
}
