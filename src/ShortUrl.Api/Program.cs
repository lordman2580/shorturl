using Serilog;
using ShortUrl.Api.Configuration;
using ShortUrl.Api.DependencyInjection;
using ShortUrl.Api.Endpoints;
using ShortUrl.Api.Middleware;
using ShortUrl.Api.Startup;
using ShortUrl.Application.DependencyInjection;
using ShortUrl.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEncryptedConfiguration();

builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .WriteTo.Console());

builder.Services
    .AddApi(builder.Configuration)
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

await app.Services.RunMigrationsAsync();

app.UseSerilogRequestLogging();
app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapEndpoints();
app.Run();

public partial class Program;
