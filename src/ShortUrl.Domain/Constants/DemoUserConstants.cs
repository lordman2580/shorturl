namespace ShortUrl.Domain.Constants;

/// <summary>
/// Stable identity for the seeded demo user (DbUp script 007). The frontend
/// "demo user" sign-in button posts <c>POST /auth/dev/sign-in</c> with
/// <c>userId = <see cref="Subject"/></c>, which upserts onto this row.
/// Tests use these values to assert seeding occurred.
/// </summary>
public static class DemoUserConstants
{
    public static readonly Guid Id = Guid.Parse("00000000-0000-0000-0000-000000000010");
    public const string Provider = "dev";
    public const string Subject = "demo";
    public const string Email = "demo@shorturl.local";
}
