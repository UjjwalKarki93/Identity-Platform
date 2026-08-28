using Identity.Application.Common;

namespace Identity.Application.Development;

/// <summary>
/// Describes a user row inserted by the API development seeder.
/// Linked from <c>DevelopmentIdentitySeeder</c> → PostgreSQL <c>users</c> table →
/// <c>IUserLookup</c> → OTP request/delivery handlers.
/// </summary>
public sealed class DevelopmentUserSeedDto : DtoBase
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public DevelopmentUserSeedDto()
    {
    }

    public DevelopmentUserSeedDto(Guid id, string email, string displayName)
    {
        Id = id;
        Email = email;
        DisplayName = displayName;
    }
}
