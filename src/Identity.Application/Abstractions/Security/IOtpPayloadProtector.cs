namespace Identity.Application.Abstractions.Security;

/// <summary>
/// Protects short-lived OTP plaintext for outbox/RabbitMQ payloads using AES-GCM.
/// The challenge table stores only a hash; this protector is for delivery only.
/// </summary>
public interface IOtpPayloadProtector
{
    string Protect(string plaintext);

    string Unprotect(string protectedPayload);
}
