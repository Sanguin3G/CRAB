using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Crab.Integration.Configuration;
using Crab.Integration.Crm;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Crab.Integration.Hosting;

/// <summary>Service registrations shared by Crab.Api and Crab.McpServer.</summary>
public static class CrabHostingExtensions
{
    /// <summary>Validates <see cref="DemoAuthOptions"/> and accepts the API's signed demo bearer tokens.</summary>
    public static IServiceCollection AddCrabDemoJwtBearer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DemoAuthOptions>()
            .Bind(configuration.GetSection(DemoAuthOptions.SectionName))
            .Validate(options => options.SigningKey.Length >= 32, "DemoAuth:SigningKey must be at least 32 characters and supplied through a secret or environment variable.")
            .ValidateOnStart();

        var auth = configuration.GetSection(DemoAuthOptions.SectionName).Get<DemoAuthOptions>() ?? new DemoAuthOptions();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = auth.Issuer,
                    ValidateAudience = true,
                    ValidAudience = auth.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(auth.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };
                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("Crab.Auth")
                            .LogWarning("Demo bearer authentication failed: {FailureType}", context.Exception.GetType().Name);
                        return Task.CompletedTask;
                    }
                };
            });

        return services;
    }

    /// <summary>Registers the typed <see cref="ICrmClient"/> for the configured CRM provider.</summary>
    public static IServiceCollection AddCrabCrmClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CrmApiOptions>()
            .Bind(configuration.GetSection(CrmApiOptions.SectionName))
            .Validate(options => CrmApiOptions.IsSupportedProvider(options.Provider), "CrmApi:Provider must be LocalMock until a real CRM adapter is implemented.")
            .Validate(options => options.TimeoutSeconds is > 0 and <= 120, "CrmApi:TimeoutSeconds must be between 1 and 120 seconds.")
            .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.BaseUrl), "CrmApi:BaseUrl is required when CRM integration is enabled.")
            .Validate(options => CrmApiOptions.HasValidBaseUrl(options.BaseUrl), "CrmApi:BaseUrl must be an absolute HTTP or HTTPS URL when supplied.")
            .ValidateOnStart();

        services.AddHttpClient<ICrmClient, MockCrmClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<CrmApiOptions>>().Value;

            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (options.Enabled && Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri))
            {
                client.BaseAddress = baseUri;
            }
        });

        return services;
    }
}
