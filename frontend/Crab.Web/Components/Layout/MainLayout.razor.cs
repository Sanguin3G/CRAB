using Crab.Web.Preferences;
using Crab.Web.Services;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Layout;

public partial class MainLayout : IAsyncDisposable
{
    [Inject]
    private UserPreferencesService preferences { get; set; } = null!;

    [Inject]
    private DemoWorkspaceSession demoWorkspaceSession { get; set; } = null!;

    [Inject]
    private DemoAuthSession authSession { get; set; } = null!;

    [Inject]
    private NavigationManager navigation { get; set; } = null!;

    [Inject]
    private AssistantWorkspaceState assistantState { get; set; } = null!;

    [Inject]
    private EphemeralAssistantConversationStore conversationStore { get; set; } = null!;

    [Inject]
    private AssistantConversationSessionInterop conversationSessionInterop { get; set; } = null!;

    [Inject]
    private CrabApiClient apiClient { get; set; } = null!;

    private NavigationMode navigationMode = NavigationMode.Expanded;
    private bool userMenuOpen;
    private bool appearanceMenuOpen;
    private bool isSessionReady;

    protected override void OnInitialized() => demoWorkspaceSession.Changed += HandleDemoSessionChanged;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        await Task.WhenAll(preferences.EnsureLoadedAsync(), demoWorkspaceSession.EnsureLoadedAsync());
        isSessionReady = true;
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

    private async Task EnterDemoWorkspaceAsync(string displayName)
    {
        await demoWorkspaceSession.OpenAsync(displayName);
        navigation.NavigateTo("/");
    }

    private async Task SignOutAsync()
    {
        if (assistantState.ConversationId is Guid conversationId)
        {
            try
            {
                await apiClient.DeleteConversationSessionAsync(conversationId);
            }
            catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
            {
                // Browser state is still cleared below if the API is unavailable.
            }
        }

        conversationStore.Remove(assistantState.ConversationId);
        assistantState.StartNewConversation(preferences.Current);
        assistantState.ClearWorkspaceCustomer();
        await conversationSessionInterop.ClearAsync();
        await demoWorkspaceSession.SignOutAsync();
        await authSession.ClearAsync();
        await CloseMenusAsync();
        navigation.NavigateTo("/login");
    }

    private void HandleDemoSessionChanged(object? sender, EventArgs args) => _ = InvokeAsync(StateHasChanged);

    public async ValueTask DisposeAsync()
    {
        demoWorkspaceSession.Changed -= HandleDemoSessionChanged;
        await preferences.DisposeAsync();
        await demoWorkspaceSession.DisposeAsync();
        await authSession.DisposeAsync();
        await conversationSessionInterop.DisposeAsync();
    }
}
