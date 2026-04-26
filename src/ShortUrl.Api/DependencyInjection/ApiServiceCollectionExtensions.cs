using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ShortUrl.Api.Authorization;
using ShortUrl.Api.Endpoints;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Api.DependencyInjection;

public static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(config);

        services.AddHttpContextAccessor();
        services.AddProblemDetails();
        services.AddHealthChecks();
        services.AddEndpointsApiExplorer();

        services.AddEndpoints(typeof(ApiServiceCollectionExtensions).Assembly);

        services.AddScoped<ICurrentUserContext, HttpCurrentUserContext>();

        // Auth: JwtBearer for our own JWTs, Cookie for the OAuth round-trip,
        // and Google OAuth handler for the consent flow.
        var auth = config.GetSection(AuthOptions.Section).Get<AuthOptions>() ?? new AuthOptions();

        services.AddAuthentication(o =>
            {
                o.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
                o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                o.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                o.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie()
            .AddJwtBearer(o =>
            {
                var keyBytes = TryFromBase64(auth.SigningKey) ?? Encoding.UTF8.GetBytes(auth.SigningKey);
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidIssuer = auth.Issuer,
                    ValidAudience = auth.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(keyBytes)
                };
            })
            .AddGoogle("Google", o =>
            {
                o.ClientId = auth.GoogleClientId;
                o.ClientSecret = auth.GoogleClientSecret;
                o.CallbackPath = "/signin-google";
                o.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            });

        services.AddAuthorization(o =>
        {
            o.AddPolicy("Authenticated", p => p.RequireAuthenticatedUser());
            o.AddPolicy("AdminOnly", p => p.RequireRole("admin"));
        });

        return services;
    }

    private static byte[]? TryFromBase64(string s)
    {
        try { return Convert.FromBase64String(s); }
        catch (FormatException) { return null; }
    }
}
