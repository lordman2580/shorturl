using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Domain.ValueObjects;

namespace ShortUrl.Application.Abstractions.ShortCodeGenerator;

public interface IShortCodeGenerator
{
    Task<ShortCode> GenerateAsync(IUnitOfWork uow, CancellationToken ct);
}
