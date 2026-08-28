using Identity.Application.Abstractions.Email;
using Identity.Application.Otp;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Identity.Infrastructure.Email;

/// <summary>
/// Sends OTP email through SMTP using MailKit.
/// Used for <c>Smtp</c>, <c>Brevo</c>, <c>AmazonSes</c>, and <c>Resend</c> providers
/// (all share the same adapter; only <c>Email:Smtp</c> host/credentials differ).
/// Called from <see cref="OtpDeliveryProcessor"/> via <see cref="ConfiguredEmailSender"/>.
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(EmailMessageDto message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        var mime = BuildMimeMessage(message);

        using var client = new SmtpClient();
        try
        {
            var socketOptions = _options.Smtp.UseStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.None;

            await client.ConnectAsync(_options.Smtp.Host, _options.Smtp.Port, socketOptions, cancellationToken)
                .ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(_options.Smtp.UserName))
            {
                await client.AuthenticateAsync(_options.Smtp.UserName, _options.Smtp.Password, cancellationToken)
                    .ConfigureAwait(false);
            }

            await client.SendAsync(mime, cancellationToken).ConfigureAwait(false);
            await client.DisconnectAsync(true, cancellationToken).ConfigureAwait(false);

            _logger.LogInformation(
                "OTP email accepted for delivery. Event={Event} From={From} ToHost={ToHost} Subject={Subject} Provider={Provider}",
                "OtpEmailAccepted",
                _options.FromAddress,
                EmailAddressHost.Of(message.To),
                message.Subject,
                _options.Provider);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(
                ex,
                "OTP SMTP send failed. Event={Event} ToHost={ToHost} Provider={Provider}",
                "OtpEmailSmtpFailed",
                EmailAddressHost.Of(message.To),
                _options.Provider);
            throw new InvalidOperationException("OTP email delivery failed.", ex);
        }
    }

    private MimeMessage BuildMimeMessage(EmailMessageDto message)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;
        mime.Body = new TextPart("plain") { Text = message.PlainTextBody };
        return mime;
    }
}
