namespace Identity.Domain.Users;

/// <summary>
/// Minimum identity record required for OTP delivery targeting.
/// Registration, login, and password features are not implemented.
/// </summary>
public sealed class User
{
    private User()
    {
    }

    private User(Guid id, string email, DateTimeOffset createdAt)
    {
        Id = id;
        Email = email;
        CreatedAt = createdAt;
        Status = UserStatus.Active;
    }

    public Guid Id { get; private set; }

    public string Email { get; private set; } = null!;

    public UserStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public bool CanReceiveOtp => Status is UserStatus.Active or UserStatus.PendingVerification;

    public static User Create(string email, DateTimeOffset now) =>
        Create(Guid.NewGuid(), email, now);

    public static User Create(Guid id, string email, DateTimeOffset now)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("User ID cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        return new User(id, email.Trim(), now);
    }

    public void ChangeEmail(string email, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        Email = email.Trim();
        UpdatedAt = now;
    }

    public void Disable(DateTimeOffset now)
    {
        Status = UserStatus.Disabled;
        UpdatedAt = now;
    }
}
