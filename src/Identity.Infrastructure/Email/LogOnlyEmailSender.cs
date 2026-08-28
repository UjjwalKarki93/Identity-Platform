using Identity.Application.Abstractions.Email;
using Identity.Application.Otp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Email;

public sealed class LogOnlyEmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly ILogger<LogOnlyEmailSender> _logger;

    public LogOnlyEmailSender(IOptions<EmailOptions> options, ILogger<LogOnlyEmailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        _logger.LogInformation(
            "OTP email accepted for delivery. Event={Event} From={From} ToHost={ToHost} Subject={Subject} Provider={Provider}",
            "OtpEmailAccepted",
            _options.FromAddress,
            EmailAddressHost.Of(message.To),
            message.Subject,
            _options.Provider);

        return Task.CompletedTask;
    }
}
