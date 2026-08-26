using Microsoft.AspNetCore.Components;
using Crab.Web.Components.Workspace;
using Crab.Web.Services;

namespace Crab.Web.Components.Pages;

public partial class Assistant
{
    [Parameter, SupplyParameterFromQuery(Name = "prompt")]
    public string? Prompt { get; set; }

    [Parameter, SupplyParameterFromQuery(Name = "measurementRunId")]
    public Guid? MeasurementRunId { get; set; }

    [Parameter, SupplyParameterFromQuery(Name = "draftScenario")]
    public string? DraftScenarioId { get; set; }

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private AssistantWorkspaceState AssistantState { get; set; } = null!;

    private Task ReturnToWorkspaceAsync(AssistantLayoutMode _)
    {
        Navigation.NavigateTo("/workspace");
        return Task.CompletedTask;
    }
}
