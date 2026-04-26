using ShortUrl.Domain.Enums;

namespace ShortUrl.Domain.Constants;

public static class RoleConstants
{
    public static readonly Guid AdminId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    public static readonly Guid FreeUserId = Guid.Parse("00000000-0000-0000-0000-000000000002");
    public static readonly Guid PaidUserId = Guid.Parse("00000000-0000-0000-0000-000000000003");

    public const string AdminName = "admin";
    public const string FreeUserName = "free_user";
    public const string PaidUserName = "paid_user";

    public static Guid IdOf(UserRole role) => role switch
    {
        UserRole.Admin => AdminId,
        UserRole.FreeUser => FreeUserId,
        UserRole.PaidUser => PaidUserId,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown role")
    };

    public static string NameOf(UserRole role) => role switch
    {
        UserRole.Admin => AdminName,
        UserRole.FreeUser => FreeUserName,
        UserRole.PaidUser => PaidUserName,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown role")
    };

    public static UserRole FromName(string name) => name switch
    {
        AdminName => UserRole.Admin,
        FreeUserName => UserRole.FreeUser,
        PaidUserName => UserRole.PaidUser,
        _ => throw new ArgumentException($"Unknown role name: {name}", nameof(name))
    };

    public static UserRole FromId(Guid id)
    {
        if (id == AdminId) return UserRole.Admin;
        if (id == FreeUserId) return UserRole.FreeUser;
        if (id == PaidUserId) return UserRole.PaidUser;
        throw new ArgumentException($"Unknown role id: {id}", nameof(id));
    }
}
