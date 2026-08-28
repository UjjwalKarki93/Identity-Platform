namespace Identity.Infrastructure.Email;

internal static class EmailAddressHost
{
    public static string Of(string address)
    {
        var at = address.LastIndexOf('@');
        return at >= 0 && at < address.Length - 1 ? address[(at + 1)..] : "unknown";
    }
}
