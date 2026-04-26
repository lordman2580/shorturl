using FluentValidation;
using ShortUrl.Domain.ValueObjects;

namespace ShortUrl.Application.ShortLinks.Create;

public sealed class CreateShortLinkValidator : AbstractValidator<CreateShortLinkCommand>
{
    private const string Base62Pattern = "^[0-9A-Za-z]+$";

    public CreateShortLinkValidator()
    {
        RuleFor(x => x.OriginalUrl)
            .NotEmpty().WithMessage("OriginalUrl is required.")
            .MaximumLength(OriginalUrl.MaxLength)
                .WithMessage($"OriginalUrl exceeds {OriginalUrl.MaxLength} chars.")
            .Must(IsHttpOrHttps).WithMessage("OriginalUrl must be an http(s) absolute URI.");

        // Custom alias is optional; when present apply Base62 + length rules.
        When(x => !string.IsNullOrEmpty(x.CustomAlias), () =>
        {
            RuleFor(x => x.CustomAlias!)
                .MinimumLength(3).WithMessage("CustomAlias must be at least 3 chars.")
                .MaximumLength(ShortCode.MaxLength)
                    .WithMessage($"CustomAlias exceeds {ShortCode.MaxLength} chars.")
                .Matches(Base62Pattern)
                    .WithMessage("CustomAlias may only contain Base62 chars (0-9 A-Z a-z).");
        });

        // ExpiresAt must be in the future when supplied (we compare against the
        // current UTC time at validation time — close enough; service double-checks).
        When(x => x.ExpiresAt.HasValue, () =>
        {
            RuleFor(x => x.ExpiresAt!.Value)
                .GreaterThan(DateTimeOffset.UtcNow)
                    .WithMessage("ExpiresAt must be in the future.");
        });
    }

    private static bool IsHttpOrHttps(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return false;
        return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
    }
}
