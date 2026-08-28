namespace Identity.Application.Otp.Delivery;

/// <summary>
/// Maps OTP delivery data to an email DTO.
/// Keeps wording in one place for <see cref="OtpDeliveryProcessor"/> and future template providers.
/// </summary>
internal static class OtpEmailComposer
{
    private const string Subject = "Your verification code";

    public static OtpEmailNotificationDto Compose(string destinationEmail, string code) =>
        new OtpEmailNotificationDto(
            destinationEmail,
            Subject,
            $"Your verification code is {code}. It expires soon. If you did not request this, ignore this message.");
}
