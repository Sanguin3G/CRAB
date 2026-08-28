using Crab.Api.Configuration;
using Crab.Api.Integrations.Crm;
using Crab.McpServer.Tools;
using Microsoft.Extensions.Options;
using Crab.Api.Auth;
using Crab.McpServer.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Crab.McpServer;

public sealed class McpServerProgram
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Configuration.AddUserSecrets<McpServerProgram>(optional: true);

        if (builder.Environment.IsEnvironment("Testing"))
        {
            builder.Configuration["DemoAuth:SigningKey"] = "testing-only-crab-demo-signing-key-please-do-not-use";
        }

        builder.Services.AddHealthChecks();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<DemoToolAuthorizationPolicy>();
        builder.Services.AddSingleton<McpToolAuthorization>();
        builder.Services.AddOptions<DemoAuthOptions>()
            .Bind(builder.Configuration.GetSection(DemoAuthOptions.SectionName))
            .Validate(options => options.SigningKey.Length >= 32, "DemoAuth:SigningKey must be at least 32 characters.")
            .ValidateOnStart();
        var authOptions = builder.Configuration.GetSection(DemoAuthOptions.SectionName).Get<DemoAuthOptions>() ?? new DemoAuthOptions();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options => options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = authOptions.Issuer,
                ValidateAudience = true,
                ValidAudience = authOptions.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authOptions.SigningKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                RoleClaimType = System.Security.Claims.ClaimTypes.Role
            });
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddOptions<CrmApiOptions>()
            .Bind(builder.Configuration.GetSection(CrmApiOptions.SectionName))
            .Validate(options => CrmApiOptions.IsSupportedProvider(options.Provider), "CrmApi:Provider must be LocalMock until a real CRM adapter is implemented.")
            .Validate(options => options.TimeoutSeconds is > 0 and <= 120, "CrmApi:TimeoutSeconds must be between 1 and 120 seconds.")
            .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.BaseUrl), "CrmApi:BaseUrl is required when CRM integration is enabled.")
            .Validate(options => CrmApiOptions.HasValidBaseUrl(options.BaseUrl), "CrmApi:BaseUrl must be an absolute HTTP or HTTPS URL when supplied.")
            .ValidateOnStart();
        builder.Services.AddHttpClient<ICrmClient, MockCrmClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<CrmApiOptions>>().Value;

            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.Accept.Add(
                new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

            if (options.Enabled && Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri))
            {
                client.BaseAddress = baseUri;
            }
        });
        builder.Services.AddMcpServer()
            .WithHttpTransport(options => options.Stateless = true)
            .WithTools<CrmMcpTools>();

        var app = builder.Build();

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealthChecks("/health");
        app.MapMcp("/mcp");

        app.Run();
    }
}
