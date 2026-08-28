namespace Identity.Domain.Otp;

public enum OtpStatus
{
    Pending = 1,
    Consumed = 2,
    Expired = 3,
    Locked = 4,
    Invalidated = 5
}
