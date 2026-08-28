namespace Identity.Domain.Otp;

/// <summary>
/// Reason an OTP challenge was issued. Other authentication features are not implemented here.
/// </summary>
public enum OtpPurpose
{
    EmailVerification = 1,
    PasswordReset = 2,
    Login = 3,
    Mfa = 4
}
