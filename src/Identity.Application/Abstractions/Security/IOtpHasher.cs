namespace Identity.Application.Abstractions.Security;

public interface IOtpHasher
{
    string Hash(string code);

    bool Verify(string code, string hash);
}
