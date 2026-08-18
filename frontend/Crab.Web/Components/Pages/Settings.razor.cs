using Crab.Contracts.AI;
using Crab.Web.Configuration;
using Crab.Web.Preferences;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Pages;

public partial class Settings
{
    [Inject]
    private UserPreferencesService Preferences { get; set; } = null!;

    private CrabModelProfile selectedModel = CrabModelProfile.Economy;
    private ReasoningPreference selectedReasoning = ReasoningPreference.Automatic;
    private bool preferencesLoaded;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        await Preferences.EnsureLoadedAsync();
        selectedModel = Preferences.Current.DefaultModel;
        selectedReasoning = Preferences.Current.Reasoning;
        preferencesLoaded = true;
        await InvokeAsync(StateHasChanged);
    }

    private async Task HandleModelChanged(ChangeEventArgs args)
    {
        if (!Enum.TryParse<CrabModelProfile>(args.Value?.ToString(), ignoreCase: true, out var model))
        {
            return;
        }

        selectedModel = model;
        await Preferences.SetDefaultModelAsync(model);
    }

    private async Task HandleReasoningChanged(ChangeEventArgs args)
    {
        if (!Enum.TryParse<ReasoningPreference>(args.Value?.ToString(), ignoreCase: true, out var reasoning))
        {
            return;
        }

        selectedReasoning = reasoning;
        await Preferences.SetReasoningAsync(reasoning);
    }
}
