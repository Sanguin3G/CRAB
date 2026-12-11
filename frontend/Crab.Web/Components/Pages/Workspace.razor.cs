using Microsoft.AspNetCore.Components;
using Crab.Web.Components.Workspace;
using Crab.Web.Services;

using Crab.Contracts.Customers;

namespace Crab.Web.Components.Pages;

public partial class Workspace
{
    [Inject]
    private AssistantWorkspaceState AssistantState { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "customerId")]
    public string? CustomerId { get; set; }

    [SupplyParameterFromQuery(Name = "maturing")]
    public int? MaturingWithinDays { get; set; }

    private AssistantLayoutMode assistantLayoutMode = AssistantLayoutMode.Docked;

    private Task SetWorkspaceCustomerAsync(CustomerDetails? customer)
    {
        AssistantState.SetWorkspaceCustomer(customer);
        return Task.CompletedTask;
    }

    private Task SetAssistantLayoutModeAsync(AssistantLayoutMode mode)
    {
        if (mode == AssistantLayoutMode.Focus)
        {
            Navigation.NavigateTo("/assistant");
            return Task.CompletedTask;
        }

        assistantLayoutMode = mode;
        return Task.CompletedTask;
    }

    private Task ShowAssistantAsync()
    {
        assistantLayoutMode = AssistantLayoutMode.Docked;
        return Task.CompletedTask;
    }
}
