namespace Identity.Domain.Otp;

public abstract class OtpDomainException : InvalidOperationException
{
    protected OtpDomainException(string message)
        : base(message)
    {
    }
}

public sealed class OtpExpiredException : OtpDomainException
{
    public OtpExpiredException()
        : base("The OTP challenge is expired.")
    {
    }
}

public sealed class OtpAlreadyConsumedException : OtpDomainException
{
    public OtpAlreadyConsumedException()
        : base("The OTP challenge has already been consumed.")
    {
    }
}

public sealed class OtpLockedException : OtpDomainException
{
    public OtpLockedException()
        : base("The OTP challenge is locked.")
    {
    }
}

public sealed class OtpInvalidatedException : OtpDomainException
{
    public OtpInvalidatedException()
        : base("The OTP challenge has been invalidated.")
    {
    }
}

public sealed class OtpNotPendingException : OtpDomainException
{
    public OtpNotPendingException()
        : base("The OTP challenge is not pending.")
    {
    }
}
