using Microsoft.JSInterop;

namespace Crab.Web.Preferences;

public sealed class DemoWorkspaceSessionInterop(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./Components/Layout/MainLayout.razor.js";
    private IJSObjectReference? module;

    public async Task<StoredDemoWorkspaceSession?> LoadAsync()
    {
        var sessionModule = await GetModuleAsync();
        return await sessionModule.InvokeAsync<StoredDemoWorkspaceSession?>("loadDemoWorkspaceSession");
    }

    public async Task SaveAsync(bool isOpen, string displayName)
    {
        var sessionModule = await GetModuleAsync();
        await sessionModule.InvokeVoidAsync("saveDemoWorkspaceSession", isOpen, displayName);
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync() =>
        module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (module is not null)
            {
                await module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
        }
    }
}

public sealed class StoredDemoWorkspaceSession
{
    public bool IsOpen { get; set; }

    public string DisplayName { get; set; } = string.Empty;
}
