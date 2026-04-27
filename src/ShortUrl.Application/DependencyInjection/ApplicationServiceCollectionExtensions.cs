using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShortUrl.Application.ShortLinks.Create;
using ShortUrl.Application.ShortLinks.Delete;
using ShortUrl.Application.ShortLinks.Redirect;
using ShortUrl.Application.ShortLinks.Stats;
using ShortUrl.Application.Users.Refresh;
using ShortUrl.Application.Users.SignIn;

namespace ShortUrl.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICreateShortLinkService, CreateShortLinkService>();
        services.AddScoped<IRedirectService, RedirectService>();
        services.AddScoped<IStatsService, StatsService>();
        services.AddScoped<IDeleteShortLinkService, DeleteShortLinkService>();
        services.AddScoped<IGoogleSignInService, GoogleSignInService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();

        services.AddValidatorsFromAssemblyContaining<CreateShortLinkValidator>();

        return services;
    }
}
