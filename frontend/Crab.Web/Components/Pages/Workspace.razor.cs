using Microsoft.AspNetCore.Components;
using Crab.Web.Components.Workspace;

using Crab.Contracts.Customers;

namespace Crab.Web.Components.Pages;

public partial class Workspace
{
    private AssistantLayoutMode assistantLayoutMode = AssistantLayoutMode.Docked;
    private CustomerDetails? activeCustomer;

    private Task SetActiveCustomerAsync(CustomerDetails? customer)
    {
        activeCustomer = customer;
        return Task.CompletedTask;
    }

    private Task SetAssistantLayoutModeAsync(AssistantLayoutMode mode)
    {
        assistantLayoutMode = mode;
        return Task.CompletedTask;
    }

    private Task ShowAssistantAsync()
    {
        assistantLayoutMode = AssistantLayoutMode.Docked;
        return Task.CompletedTask;
    }
}
