using Identity.Application.Abstractions.Email;
using Identity.Application.Otp;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Email;

/// <summary>
/// Development-only sender: logs metadata and optionally writes plaintext OTP to a local file.
/// Linked from <see cref="EmailSenderFactory"/> when <c>Email:Provider=Development</c>.
/// </summary>
public sealed class DevelopmentEmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<DevelopmentEmailSender> _logger;

    public DevelopmentEmailSender(
        IOptions<EmailOptions> options,
        IHostEnvironment environment,
        ILogger<DevelopmentEmailSender> logger)
    {
        _options = options.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task SendAsync(EmailMessageDto message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        LogAccepted(message);

        if (!CanWriteDevInbox())
        {
            return;
        }

        Directory.CreateDirectory(InboxDirectory());
        var path = Path.Combine(InboxDirectory(), $"{Guid.NewGuid():D}.txt");
        var contents =
            $"""
            From: {_options.FromAddress}
            To: {message.To}
            Subject: {message.Subject}

            {message.PlainTextBody}
            """;

        await File.WriteAllTextAsync(path, contents, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation(
            "OTP development inbox file written. Event={Event} Path={Path}",
            "OtpDevInboxWritten",
            path);
    }

    private void LogAccepted(EmailMessageDto message) =>
        _logger.LogInformation(
            "OTP email accepted for delivery. Event={Event} From={From} ToHost={ToHost} Subject={Subject} Provider={Provider}",
            "OtpEmailAccepted",
            _options.FromAddress,
            EmailAddressHost.Of(message.To),
            message.Subject,
            _options.Provider);

    private bool CanWriteDevInbox()
    {
        if (!_options.AllowPlaintextDevInbox)
        {
            return false;
        }

        if (_environment.IsProduction())
        {
            throw new InvalidOperationException("Plaintext OTP development inbox cannot run in Production.");
        }

        return string.Equals(_options.Provider, EmailOptions.DevelopmentProvider, StringComparison.OrdinalIgnoreCase)
               && _environment.IsDevelopment();
    }

    private string InboxDirectory() =>
        Path.IsPathRooted(_options.DevInboxPath)
            ? _options.DevInboxPath
            : Path.GetFullPath(Path.Combine(_environment.ContentRootPath, _options.DevInboxPath));
}
