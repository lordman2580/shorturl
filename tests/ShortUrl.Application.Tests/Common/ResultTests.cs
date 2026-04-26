using ShortUrl.Application.Common;

namespace ShortUrl.Application.Tests.Common;

public class ResultTests
{
    [Fact]
    public void Success_HoldsValue()
    {
        var r = Result<int>.Success(42);
        r.IsSuccess.Should().BeTrue();
        r.Value.Should().Be(42);
        r.Error.Should().Be(Error.None);
    }

    [Fact]
    public void Failure_HoldsError()
    {
        var err = Error.NotFound("X.NotFound", "missing");
        var r = Result<int>.Failure(err);
        r.IsSuccess.Should().BeFalse();
        r.Error.Should().Be(err);
    }

    [Fact]
    public void ImplicitFromValue_Succeeds()
    {
        Result<string> r = "hello";
        r.IsSuccess.Should().BeTrue();
        r.Value.Should().Be("hello");
    }

    [Fact]
    public void ImplicitFromError_Fails()
    {
        Result<string> r = Error.Conflict("dup", "duplicate");
        r.IsSuccess.Should().BeFalse();
        r.Error.Type.Should().Be(ErrorType.Conflict);
    }
}
