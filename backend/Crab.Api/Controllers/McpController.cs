using Crab.Api.AI;
using Crab.Api.Configuration;
using Crab.Contracts.Crm;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Crab.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/mcp")]
public sealed class McpController(
    ICrmMcpClient mcpClient,
    IOptions<McpCrmOptions> options,
    ILogger<McpController> logger) : ControllerBase
{
    private static readonly string[] RequiredCrmTools =
    [
        "search_customer",
        "get_customer",
        "get_customer_interactions",
        "get_customer_opportunities",
        "get_customer_campaigns"
    ];

    /// <summary>Returns safe live status for the CRM MCP capability boundary.</summary>
    [HttpGet("status")]
    [ProducesResponseType<CrmMcpStatus>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CrmMcpStatus>> GetStatus(
        CancellationToken cancellationToken = default)
    {
        var configuration = options.Value;
        if (!configuration.Enabled || !McpCrmOptions.HasValidEndpoint(configuration.Endpoint))
        {
            return Ok(CreateStatus(configured: false, available: false, discoveredToolCount: 0));
        }

        try
        {
            var toolNames = await mcpClient.ProbeToolNamesAsync(cancellationToken);
            var available = RequiredCrmTools.All(toolNames.Contains);
            return Ok(CreateStatus(configured: true, available, toolNames.Count));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unable to probe CRM MCP availability for the system status page.");
            return Ok(CreateStatus(configured: true, available: false, discoveredToolCount: 0));
        }
    }

    private static CrmMcpStatus CreateStatus(bool configured, bool available, int discoveredToolCount) =>
        new(
            "CRM MCP Server",
            configured,
            available,
            discoveredToolCount,
            RequiredCrmTools.Length);
}
