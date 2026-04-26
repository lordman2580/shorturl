using FluentValidation;

namespace ShortUrl.Api.Filters;

public sealed class ValidationFilter<T> : IEndpointFilter
{
    private readonly IValidator<T>? _validator;

    public ValidationFilter(IValidator<T>? validator = null)
    {
        _validator = validator;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (_validator is null) return await next(context);

        var arg = context.Arguments.OfType<T>().FirstOrDefault();
        if (arg is null) return await next(context);

        var result = await _validator.ValidateAsync(arg, context.HttpContext.RequestAborted);
        if (!result.IsValid)
        {
            var errors = result.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            return Results.ValidationProblem(errors);
        }
        return await next(context);
    }
}
