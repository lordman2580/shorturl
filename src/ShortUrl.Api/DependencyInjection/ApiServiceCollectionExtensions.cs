using System.Globalization;
using System.Text;
using System.Threading.RateLimiting;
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
        services.AddEndpointsApiExplorer();

        // OpenAPI document — exposes /openapi/v1.json for Scalar / Swagger / curl.
        // JWT bearer is described as a security scheme AND set as a document-level
        // requirement so Scalar attaches the token to *every* request — even
        // anonymous-allowed endpoints (e.g. POST /api/links) where the token still
        // matters for role-based rate limiting.
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((doc, _, _) =>
            {
                doc.Info = new Microsoft.OpenApi.Models.OpenApiInfo
                {
                    Title = "ShortUrl API",
                    Version = "v1",
                    Description = "Short URL service with hybrid cache, role-based rate limit, and OAuth2 + JWT auth."
                };
                doc.Components ??= new Microsoft.OpenApi.Models.OpenApiComponents();
                var bearerScheme = new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Paste the JWT issued by /auth/google/callback (or a self-minted HS256 token)."
                };
                doc.Components.SecuritySchemes["Bearer"] = bearerScheme;

                // Global security: Scalar will auto-attach the bearer header to
                // every request once the user authorises in the UI panel.
                doc.SecurityRequirements ??= new List<Microsoft.OpenApi.Models.OpenApiSecurityRequirement>();
                doc.SecurityRequirements.Add(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
                {
                    [new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                    {
                        Reference = new Microsoft.OpenApi.Models.OpenApiReference
                        {
                            Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    }] = Array.Empty<string>()
                });
                return Task.CompletedTask;
            });
        });

        // Health checks — DB + Redis tagged "ready" so /health/ready can fail
        // when a backing store is down without taking /health/live offline.
        // Connection strings resolved via DI at runtime so test factories
        // overriding configuration after AddApi() registration still work.
        services.AddHealthChecks()
            .AddNpgSql(
                sp => sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString,
                name: "postgres",
                tags: ["ready"])
            .AddRedis(
                sp => sp.GetRequiredService<IOptions<RedisOptions>>().Value.ConnectionString,
                name: "redis",
                tags: ["ready"]);

        AddGlobalIpRateLimiter(services, config);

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

    /// <summary>
    /// Global per-IP fixed-window rate limiter. Sits in front of every
    /// endpoint as the abuse-protection layer; the role-based
    /// `RedisCreateShortLinkRateLimiter` is the per-feature quota inside.
    ///
    /// 429 responses include a Retry-After header pointing to the window end.
    /// </summary>
    private static void AddGlobalIpRateLimiter(IServiceCollection services, IConfiguration config)
    {
        var limit = config.GetSection(RateLimitOptions.Section).Get<RateLimitOptions>() ?? new RateLimitOptions();
        var ip = limit.GlobalIp;

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = async (ctx, ct) =>
            {
                var retryAfter = TimeSpan.FromSeconds(ip.WindowSeconds);
                ctx.HttpContext.Response.Headers.RetryAfter =
                    ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                ctx.HttpContext.Response.ContentType = "application/problem+json";
                await ctx.HttpContext.Response.WriteAsync(
                    "{\"type\":\"https://tools.ietf.org/html/rfc6585#section-4\"," +
                    "\"title\":\"Too Many Requests\"," +
                    "\"status\":429," +
                    "\"detail\":\"Global IP rate limit exceeded.\"}",
                    ct).ConfigureAwait(false);
            };

            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                if (!ip.Enabled)
                {
                    return RateLimitPartition.GetNoLimiter("global-disabled");
                }

                var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = ip.PermitLimit,
                    Window = TimeSpan.FromSeconds(ip.WindowSeconds),
                    QueueLimit = ip.QueueLimit,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    AutoReplenishment = true
                });
            });
        });
    }
}
