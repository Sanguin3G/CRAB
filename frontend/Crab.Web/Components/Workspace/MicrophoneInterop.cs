using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crab.Web.Components.Workspace;

public sealed class MicrophoneInterop(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./Components/Workspace/AssistantPanel.razor.js";
    private IJSObjectReference? module;
    private async ValueTask<IJSObjectReference> ModuleAsync() => module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
    public async Task<IReadOnlyList<MicrophoneDevice>> ListDevicesAsync() => await (await ModuleAsync()).InvokeAsync<IReadOnlyList<MicrophoneDevice>>("listMicrophones");
    public async Task InitializeAsync(ElementReference meter, object? dotNetReference) => await (await ModuleAsync()).InvokeVoidAsync("initializeMicrophone", meter, dotNetReference);
    public async Task SetLevelElementAsync(ElementReference meter) => await (await ModuleAsync()).InvokeVoidAsync("setMicrophoneLevelElement", meter);
    public async Task StartPreviewAsync(string? deviceId, object? dotNetReference) => await (await ModuleAsync()).InvokeVoidAsync("startMicrophonePreview", deviceId, dotNetReference);
    public async Task StopPreviewAsync() => await (await ModuleAsync()).InvokeVoidAsync("stopMicrophonePreview");
    public async Task StartAsync(string? deviceId, object? dotNetReference) => await (await ModuleAsync()).InvokeVoidAsync("startMicrophone", deviceId, dotNetReference);
    public async Task<IJSStreamReference> StopAsync() => await (await ModuleAsync()).InvokeAsync<IJSStreamReference>("stopMicrophone");
    public async Task CancelAsync() => await (await ModuleAsync()).InvokeVoidAsync("cancelMicrophone");
    public async ValueTask DisposeAsync()
    {
        try { if (module is not null) { await module.InvokeVoidAsync("disposeMicrophone"); await module.DisposeAsync(); } }
        catch (JSDisconnectedException) { }
    }
}

public sealed record MicrophoneDevice(string DeviceId, string Label);
