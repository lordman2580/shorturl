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
        AddCors(services, config);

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
    /// Global per-IP **token bucket** rate limiter (P3.6.0 — strict 30s/1 default).
    /// Sits in front of every endpoint as the abuse-protection layer; the role-based
    /// <c>RedisCreateShortLinkRateLimiter</c> is the per-feature quota inside.
    ///
    /// Token bucket (not fixed window) is mandatory: fixed window would allow two
    /// requests inside ~1s at the window boundary (end of window N + start of N+1),
    /// violating the strict "≥30s between requests" guarantee.
    ///
    /// `BypassPaths` (default `/health/live`, `/health/ready`) skip the limiter so
    /// Azure Container Apps health probes don't get throttled into a restart loop.
    /// 429 responses carry a Retry-After header derived from the replenishment period.
    ///
    /// Options are read via <see cref="IOptionsMonitor{T}"/> so config overrides
    /// applied AFTER service registration (e.g. WebApplicationFactory test
    /// factories) are honoured at request time, not stale from startup.
    /// </summary>
    /// <summary>
    /// CORS policies (P3-Sec-04). Two named policies:
    /// - <c>Public</c>: applied globally to anonymous endpoints. AllowAnyOrigin +
    ///   DisallowCredentials (no cookies → CSRF moot). Suitable for demo public API.
    /// - <c>OAuthCallback</c>: applied only to the OAuth callback path; allows the
    ///   specific origins listed in config + AllowCredentials (cookie-bearing flow).
    ///   Empty origin list = policy is unused (default for projects without a frontend).
    /// </summary>
    private static void AddCors(IServiceCollection services, IConfiguration config)
    {
        var corsOptions = config.GetSection(CorsOptions.Section).Get<CorsOptions>() ?? new CorsOptions();

        services.AddCors(options =>
        {
            options.AddPolicy("Public", b =>
            {
                if (corsOptions.PublicAllowAnyOrigin)
                {
                    b.AllowAnyOrigin();
                }
                b.AllowAnyMethod()
                 .AllowAnyHeader()
                 .DisallowCredentials();
            });

            if (corsOptions.OAuthCallbackOrigins.Length > 0)
            {
                options.AddPolicy("OAuthCallback", b => b
                    .WithOrigins(corsOptions.OAuthCallbackOrigins)
                    .AllowCredentials()
                    .AllowAnyHeader()
                    .AllowAnyMethod());
            }
        });
    }

    private static void AddGlobalIpRateLimiter(IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<RateLimitOptions>().Bind(config.GetSection(RateLimitOptions.Section));

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = async (ctx, ct) =>
            {
                var monitor = ctx.HttpContext.RequestServices.GetRequiredService<IOptionsMonitor<RateLimitOptions>>();
                var ip = monitor.CurrentValue.GlobalIp;
                var retryAfter = TimeSpan.FromSeconds(ip.ReplenishmentPeriodSeconds);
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
                var monitor = httpContext.RequestServices.GetRequiredService<IOptionsMonitor<RateLimitOptions>>();
                var ip = monitor.CurrentValue.GlobalIp;

                if (!ip.Enabled)
                {
                    return RateLimitPartition.GetNoLimiter("global-disabled");
                }

                // Bypass health probes + auth flows (and any operator-configured paths).
                // Path entries ending in `/` are prefix matches (e.g. `/auth/` covers
                // every `/auth/*` route); others are exact matches.
                var path = httpContext.Request.Path.Value;
                if (path is not null && ip.BypassPaths is { Length: > 0 } paths)
                {
                    foreach (var p in paths)
                    {
                        var isPrefix = p.EndsWith('/');
                        var match = isPrefix
                            ? path.StartsWith(p, StringComparison.OrdinalIgnoreCase)
                            : string.Equals(path, p, StringComparison.OrdinalIgnoreCase);
                        if (match)
                        {
                            return RateLimitPartition.GetNoLimiter("global-bypass");
                        }
                    }
                }

                var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetTokenBucketLimiter(key, _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = ip.TokenLimit,
                    TokensPerPeriod = ip.TokensPerPeriod,
                    ReplenishmentPeriod = TimeSpan.FromSeconds(ip.ReplenishmentPeriodSeconds),
                    QueueLimit = ip.QueueLimit,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    AutoReplenishment = true
                });
            });
        });
    }
}
