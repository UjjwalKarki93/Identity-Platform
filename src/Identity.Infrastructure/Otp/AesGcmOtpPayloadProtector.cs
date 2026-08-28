using System.Security.Cryptography;
using System.Text;
using Identity.Application.Abstractions.Security;
using Identity.Application.Otp;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Otp;

public sealed class AesGcmOtpPayloadProtector : IOtpPayloadProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const string Prefix = "v1";

    private readonly byte[] _key;

    public AesGcmOtpPayloadProtector(IOptions<OtpOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _key = Convert.FromBase64String(options.Value.PayloadProtectionKey);
        if (_key.Length != 32)
        {
            throw new InvalidOperationException("Otp:PayloadProtectionKey must be 32 bytes.");
        }
    }

    public string Protect(string plaintext)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintext);

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var cipher = new byte[plainBytes.Length];
        var tag = new byte[TagSize];

        using (var aes = new AesGcm(_key, TagSize))
        {
            aes.Encrypt(nonce, plainBytes, cipher, tag);
        }

        CryptographicOperations.ZeroMemory(plainBytes);

        return string.Join(
            '.',
            Prefix,
            Convert.ToBase64String(nonce),
            Convert.ToBase64String(cipher),
            Convert.ToBase64String(tag));
    }

    public string Unprotect(string protectedPayload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedPayload);

        var parts = protectedPayload.Split('.');
        if (parts.Length != 4 || !string.Equals(parts[0], Prefix, StringComparison.Ordinal))
        {
            throw new CryptographicException("Protected OTP payload is invalid.");
        }

        try
        {
            var nonce = Convert.FromBase64String(parts[1]);
            var cipher = Convert.FromBase64String(parts[2]);
            var tag = Convert.FromBase64String(parts[3]);
            var plain = new byte[cipher.Length];

            using (var aes = new AesGcm(_key, TagSize))
            {
                aes.Decrypt(nonce, cipher, tag, plain);
            }

            return Encoding.UTF8.GetString(plain);
        }
        catch (FormatException ex)
        {
            throw new CryptographicException("Protected OTP payload is invalid.", ex);
        }
    }
}
