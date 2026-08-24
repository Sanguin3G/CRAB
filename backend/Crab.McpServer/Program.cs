using Crab.Api.Configuration;
using Crab.Api.Integrations.Crm;
using Crab.McpServer.Tools;
using Microsoft.Extensions.Options;

namespace Crab.McpServer;

public sealed class McpServerProgram
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddHealthChecks();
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

        app.MapHealthChecks("/health");
        app.MapMcp("/mcp");

        app.Run();
    }
}
