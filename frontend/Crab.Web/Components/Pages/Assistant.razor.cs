using Microsoft.AspNetCore.Components;
using Crab.Web.Components.Workspace;
using Crab.Web.Services;

namespace Crab.Web.Components.Pages;

public partial class Assistant
{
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
