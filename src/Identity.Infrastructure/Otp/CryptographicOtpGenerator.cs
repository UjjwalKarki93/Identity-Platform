using System.Security.Cryptography;
using Identity.Application.Abstractions.Security;

namespace Identity.Infrastructure.Otp;

public sealed class CryptographicOtpGenerator : IOtpGenerator
{
    public string Generate(int length)
    {
        if (length < 6 || length > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "OTP length must be between 6 and 10.");
        }

        Span<char> code = stackalloc char[length];
        for (var i = 0; i < length; i++)
        {
            code[i] = (char)('0' + RandomNumberGenerator.GetInt32(10));
        }

        return new string(code);
    }
}
