using Crab.Integration.Auth;
using Crab.Integration.Hosting;
using Crab.McpServer.Auth;
using Crab.McpServer.Tools;

namespace Crab.McpServer;

/// <summary>
/// Stateless MCP server exposing role-gated CRM read tools to the Assistant.
/// Named explicitly so tests can host it beside Crab.Api's <c>Program</c>.
/// </summary>
public sealed class McpServerProgram
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddHealthChecks();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<DemoToolAuthorizationPolicy>();
        builder.Services.AddSingleton<McpToolAuthorization>();
        builder.Services.AddCrabDemoJwtBearer(builder.Configuration);
        builder.Services.AddAuthorization();
        builder.Services.AddCrabCrmClient(builder.Configuration);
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
