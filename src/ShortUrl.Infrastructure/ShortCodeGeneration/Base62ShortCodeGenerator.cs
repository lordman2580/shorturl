using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.ShortCodeGenerator;
using ShortUrl.Domain.ValueObjects;

namespace ShortUrl.Infrastructure.ShortCodeGeneration;

/// <summary>
/// Generates next code via PostgreSQL <c>nextval('short_link_seq')</c> +
/// Base62 encoding (see <see cref="ShortCode.FromBase62(long)"/>).
/// </summary>
public sealed class Base62ShortCodeGenerator : IShortCodeGenerator
{
    public Task<ShortCode> GenerateAsync(IUnitOfWork uow, CancellationToken ct)
        => throw new NotImplementedException("P1");
}
