using ShortUrl.Domain.ValueObjects;

namespace ShortUrl.Domain.Tests.ValueObjects;

public class OriginalUrlTests
{
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://example.com/path?q=1")]
    [InlineData("https://sub.example.com:8443/")]
    public void Create_ValidHttpUrl_Succeeds(string value)
    {
        var url = OriginalUrl.Create(value);
        url.Value.Should().Be(value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("not a url")]
    public void Create_Invalid_Throws(string value)
    {
        Action act = () => OriginalUrl.Create(value);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_TooLong_Throws()
    {
        var tooLong = "https://example.com/" + new string('a', OriginalUrl.MaxLength);
        Action act = () => OriginalUrl.Create(tooLong);
        act.Should().Throw<ArgumentException>();
    }
}
