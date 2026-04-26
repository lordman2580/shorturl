using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Domain.Tests.Constants;

public class RoleConstantsTests
{
    [Theory]
    [InlineData(UserRole.Admin, "admin")]
    [InlineData(UserRole.FreeUser, "free_user")]
    [InlineData(UserRole.PaidUser, "paid_user")]
    public void NameOf_ReturnsCanonicalName(UserRole role, string expected)
    {
        RoleConstants.NameOf(role).Should().Be(expected);
    }

    [Theory]
    [InlineData("admin", UserRole.Admin)]
    [InlineData("free_user", UserRole.FreeUser)]
    [InlineData("paid_user", UserRole.PaidUser)]
    public void FromName_RoundTrips(string name, UserRole expected)
    {
        RoleConstants.FromName(name).Should().Be(expected);
    }

    [Fact]
    public void IdsAreFixedAcrossEnvironments()
    {
        RoleConstants.AdminId.ToString()
            .Should().Be("00000000-0000-0000-0000-000000000001");
        RoleConstants.FreeUserId.ToString()
            .Should().Be("00000000-0000-0000-0000-000000000002");
        RoleConstants.PaidUserId.ToString()
            .Should().Be("00000000-0000-0000-0000-000000000003");
    }

    [Fact]
    public void FromName_Unknown_Throws()
    {
        Action act = () => RoleConstants.FromName("super_admin");
        act.Should().Throw<ArgumentException>();
    }
}
