using ShortUrl.Application.ShortLinks.Create;

namespace ShortUrl.Application.Tests.ShortLinks.Create;

public class CreateShortLinkValidatorTests
{
    private readonly CreateShortLinkValidator _v = new();

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://test.io/path?q=1")]
    public async Task Valid_OriginalUrl_Passes(string url)
    {
        var cmd = new CreateShortLinkCommand(url, null, null);
        var result = await _v.ValidateAsync(cmd);
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-url")]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert(1)")]
    public async Task Invalid_OriginalUrl_Fails(string url)
    {
        var cmd = new CreateShortLinkCommand(url, null, null);
        var result = await _v.ValidateAsync(cmd);
        result.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("MyAlias9")]
    [InlineData("0123456789ABCDEF")]
    public async Task Valid_CustomAlias_Passes(string alias)
    {
        var cmd = new CreateShortLinkCommand("https://example.com", alias, null);
        var result = await _v.ValidateAsync(cmd);
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("ab")]                  // too short
    [InlineData("has space")]           // invalid char
    [InlineData("dash-bad")]            // hyphen not allowed
    [InlineData("01234567890123456")]   // 17 chars > MaxLength
    public async Task Invalid_CustomAlias_Fails(string alias)
    {
        var cmd = new CreateShortLinkCommand("https://example.com", alias, null);
        var result = await _v.ValidateAsync(cmd);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task PastExpiresAt_Fails()
    {
        var cmd = new CreateShortLinkCommand(
            "https://example.com",
            null,
            DateTimeOffset.UtcNow.AddDays(-1));
        var result = await _v.ValidateAsync(cmd);
        result.IsValid.Should().BeFalse();
    }
}
