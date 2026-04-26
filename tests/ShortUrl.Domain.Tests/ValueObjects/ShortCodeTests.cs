using ShortUrl.Domain.ValueObjects;

namespace ShortUrl.Domain.Tests.ValueObjects;

public class ShortCodeTests
{
    [Theory]
    [InlineData("abc")]
    [InlineData("ABC123")]
    [InlineData("0")]
    [InlineData("Z9z9z9z9z9z9z9z9")]
    public void Create_ValidBase62_Succeeds(string value)
    {
        var code = ShortCode.Create(value);
        code.Value.Should().Be(value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc-def")]
    [InlineData("a b")]
    [InlineData("中文")]
    public void Create_InvalidChars_Throws(string value)
    {
        Action act = () => ShortCode.Create(value);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_TooLong_Throws()
    {
        var tooLong = new string('a', ShortCode.MaxLength + 1);
        Action act = () => ShortCode.Create(tooLong);
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0L, "0")]
    [InlineData(61L, "z")]
    [InlineData(62L, "10")]
    [InlineData(1_000_000L, "4C92")]
    public void FromBase62_Encodes(long id, string expected)
    {
        var code = ShortCode.FromBase62(id);
        code.Value.Should().Be(expected);
    }

    [Fact]
    public void FromBase62_NegativeId_Throws()
    {
        Action act = () => ShortCode.FromBase62(-1);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
