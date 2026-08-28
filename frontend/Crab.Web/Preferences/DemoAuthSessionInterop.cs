using Microsoft.JSInterop;

namespace Crab.Web.Preferences;

public sealed class DemoAuthSessionInterop(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./Components/Layout/MainLayout.razor.js";
    private IJSObjectReference? module;

    public async Task<string?> LoadTokenAsync() => await (await GetModuleAsync()).InvokeAsync<string?>("loadDemoAuthToken");

    public async Task SaveTokenAsync(string token) => await (await GetModuleAsync()).InvokeVoidAsync("saveDemoAuthToken", token);

    public async Task ClearTokenAsync() => await (await GetModuleAsync()).InvokeVoidAsync("clearDemoAuthToken");

    private async ValueTask<IJSObjectReference> GetModuleAsync() =>
        module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);

    public async ValueTask DisposeAsync()
    {
        try { if (module is not null) await module.DisposeAsync(); }
        catch (JSDisconnectedException) { }
    }
}
