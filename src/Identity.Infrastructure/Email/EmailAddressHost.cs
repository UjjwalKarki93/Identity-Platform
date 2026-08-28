namespace Identity.Infrastructure.Email;

/// <summary>
/// Logging helper: returns only the domain part of an email address (never the local part).
/// </summary>
internal static class EmailAddressHost
{
    public static string Of(string address)
    {
        var at = address.LastIndexOf('@');
        return at >= 0 && at < address.Length - 1 ? address[(at + 1)..] : "unknown";
    }
}
