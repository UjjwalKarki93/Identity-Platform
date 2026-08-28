using Identity.Application.Development;

namespace Identity.Api.Development;

/// <summary>
/// Catalog of development-only OTP users.
/// Consumed by <see cref="DevelopmentUserSeedService"/> on API startup (Development environment only).
/// </summary>
internal static class DevelopmentUserSeeds
{
    public static readonly DevelopmentUserSeedDto Documented = new(
        Guid.Parse("11111111-1111-1111-1111-111111111111"),
        "identity-otp-dev@yopmail.com",
        "identity-otp-dev");

    public static readonly DevelopmentUserSeedDto SwaggerExample = new(
        Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
        "identity-otp-swagger@yopmail.com",
        "identity-otp-swagger");

    /// <summary>SMTP test user — OTP is delivered to er.ujjwal2000@gmail.com via Brevo (worker).</summary>
    public static readonly DevelopmentUserSeedDto Ujjwal = new(
        Guid.Parse("22222222-2222-2222-2222-222222222222"),
        "er.ujjwal2000@gmail.com",
        "ujjwal kari");

    public static IReadOnlyList<DevelopmentUserSeedDto> All { get; } =
        [Documented, SwaggerExample, Ujjwal];
}
