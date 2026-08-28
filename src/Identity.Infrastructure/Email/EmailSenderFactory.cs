using Identity.Application.Abstractions.Email;
using Identity.Application.Otp;

namespace Identity.Infrastructure.Email;

/// <summary>
/// Resolves <see cref="IEmailSender"/> from <see cref="EmailOptions"/>.
/// Registered in <c>AddIdentityInfrastructure</c>; consumed by <see cref="ConfiguredEmailSender"/>.
/// Delivery path: RabbitMQ → <c>OtpDeliveryProcessor</c> → <c>IEmailSender</c> → concrete sender below.
/// </summary>
internal static class EmailSenderFactory
{
    public static IEmailSender Create(
        EmailOptions options,
        DevelopmentEmailSender development,
        LogOnlyEmailSender logOnly,
        SmtpEmailSender smtp)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.Equals(options.Provider, EmailOptions.DevelopmentProvider, StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(options.Smtp.Host)
                ? development
                : new CompositeEmailSender(smtp, development);
        }

        if (string.Equals(options.Provider, EmailOptions.LogOnlyProvider, StringComparison.OrdinalIgnoreCase))
        {
            return logOnly;
        }

        if (EmailOptions.IsSmtpCompatible(options.Provider))
        {
            return smtp;
        }

        throw new InvalidOperationException($"Unsupported Email:Provider '{options.Provider}'.");
    }
}
