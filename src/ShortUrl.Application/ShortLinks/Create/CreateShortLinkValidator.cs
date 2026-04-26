using FluentValidation;

namespace ShortUrl.Application.ShortLinks.Create;

public sealed class CreateShortLinkValidator : AbstractValidator<CreateShortLinkCommand>
{
    public CreateShortLinkValidator()
    {
        // P1 will fill in real rules; framework-only stub for P0.
        RuleFor(x => x.OriginalUrl).NotEmpty();
    }
}
