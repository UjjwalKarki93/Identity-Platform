using Identity.Application.Abstractions.Email;
using Identity.Application.Otp;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Email;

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

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        var host = EmailAddressHost.Of(message.To);
        _logger.LogInformation(
            "OTP email accepted for delivery. Event={Event} From={From} ToHost={ToHost} Subject={Subject} Provider={Provider}",
            "OtpEmailAccepted",
            _options.FromAddress,
            host,
            message.Subject,
            _options.Provider);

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

    private string InboxDirectory()
    {
        return Path.IsPathRooted(_options.DevInboxPath)
            ? _options.DevInboxPath
            : Path.GetFullPath(Path.Combine(_environment.ContentRootPath, _options.DevInboxPath));
    }
}
