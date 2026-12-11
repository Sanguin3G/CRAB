using System.Security.Claims;
using Crab.Api.Auth;
using Crab.Integration.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Crab.Api.Tests;

/// <summary>
/// API host for endpoint tests. Requests without a bearer token run as a synthetic
/// Relationship Manager unless they send <see cref="AnonymousHeader"/>.
/// </summary>
public class CrabApiFactory : WebApplicationFactory<Program>
{
    public const string AnonymousHeader = "X-Crab-Test-Anonymous";

    public static WebApplicationFactory<Program> Create(Action<IWebHostBuilder> configure) =>
        new CrabApiFactory().WithWebHostBuilder(configure);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services => services.AddTransient<IStartupFilter, TestUserStartupFilter>());
    }

    private sealed class TestUserStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (!context.Request.Headers.ContainsKey("Authorization") &&
                    !context.Request.Headers.ContainsKey(AnonymousHeader))
                {
                    context.User = new ClaimsPrincipal(new ClaimsIdentity(
                        [
                            new(ClaimTypes.NameIdentifier, "test-rm"),
                            new(ClaimTypes.Name, "Test Relationship Manager"),
                            new(ClaimTypes.Role, DemoRoles.RelationshipManager)
                        ],
                        authenticationType: "Test"));
                }

                await nextMiddleware();
            });
            next(app);
        };
    }
}
