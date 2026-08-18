using Crab.Web.Preferences;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Layout;

public partial class MainLayout : IAsyncDisposable
{
    [Inject]
    private UserPreferencesService preferences { get; set; } = null!;

    private NavigationMode navigationMode = NavigationMode.Expanded;
    private bool userMenuOpen;
    private bool appearanceMenuOpen;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        await preferences.EnsureLoadedAsync();
        await InvokeAsync(StateHasChanged);
    }

    private Task ToggleNavigationAsync()
    {
        navigationMode = navigationMode == NavigationMode.Expanded
            ? NavigationMode.Compact
            : NavigationMode.Expanded;
        return Task.CompletedTask;
    }

    private Task ToggleUserMenuAsync()
    {
        userMenuOpen = !userMenuOpen;
        appearanceMenuOpen = false;
        return Task.CompletedTask;
    }

    private Task ToggleAppearanceMenuAsync()
    {
        if (!userMenuOpen)
        {
            userMenuOpen = true;
        }

        appearanceMenuOpen = !appearanceMenuOpen;
        return Task.CompletedTask;
    }

    private Task CloseAppearanceMenuAsync()
    {
        appearanceMenuOpen = false;
        return Task.CompletedTask;
    }

    private Task CloseMenusAsync()
    {
        userMenuOpen = false;
        appearanceMenuOpen = false;
        return Task.CompletedTask;
    }

    private async Task SelectThemeAsync(ThemePreference theme)
    {
        await preferences.SetThemeAsync(theme);
        await CloseMenusAsync();
    }

    public ValueTask DisposeAsync() => preferences.DisposeAsync();
}
