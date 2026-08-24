using Crab.Contracts;
using Crab.Contracts.Crm;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Pages;

public partial class SystemStatus
{
    [Inject]
    private CrabApiClient ApiClient { get; set; } = null!;

    [Inject]
    private ILogger<SystemStatus> Logger { get; set; } = null!;

    private SystemInfoResponse? systemInfo;
    private CrmProviderStatus? crmStatus;
    private CrmMcpStatus? mcpStatus;
    private string? errorMessage;
    private bool isLoading;

    private string McpStatusLabel => mcpStatus switch
    {
        { Configured: false } => "Not configured",
        { Available: true } => "Connected",
        _ => "Unavailable"
    };

    private string McpStatusTone => mcpStatus switch
    {
        { Configured: false } => "neutral",
        { Available: true } => "success",
        _ => "danger"
    };

    private string McpToolSurfaceLabel => mcpStatus switch
    {
        { Available: true } => $"{mcpStatus.DiscoveredToolCount}/{mcpStatus.RequiredToolCount} required CRM tools verified",
        { Configured: false } => "MCP integration is not configured",
        _ => "Live CRM tool probe failed"
    };

    private string CrmPathStepClass => BuildPathStepClass(crmStatus?.Available == true);

    private string McpPathStepClass => BuildPathStepClass(mcpStatus?.Available == true);

    protected override async Task OnInitializedAsync()
    {
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        isLoading = true;
        errorMessage = null;

        try
        {
            systemInfo = await ApiClient.GetSystemInfoAsync();
            await Task.WhenAll(LoadCrmStatusAsync(), LoadMcpStatusAsync());
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Unable to load system information from the API.");
            systemInfo = null;
            crmStatus = null;
            mcpStatus = null;
            errorMessage = "The system status could not be loaded right now.";
        }
        finally
        {
            isLoading = false;
        }
    }

    private async Task LoadCrmStatusAsync()
    {
        try
        {
            crmStatus = await ApiClient.GetCrmProviderStatusAsync();
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Unable to load CRM provider status for the system page.");
            crmStatus = null;
        }
    }

    private async Task LoadMcpStatusAsync()
    {
        try
        {
            mcpStatus = await ApiClient.GetCrmMcpStatusAsync();
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Unable to load CRM MCP status for the system page.");
            mcpStatus = null;
        }
    }

    private static string BuildPathStepClass(bool available) =>
        available
            ? "crm-diagnostic-flow-step is-available"
            : "crm-diagnostic-flow-step is-unavailable";
}
