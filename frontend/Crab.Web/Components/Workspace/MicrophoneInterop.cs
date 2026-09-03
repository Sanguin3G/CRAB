using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crab.Web.Components.Workspace;

public sealed class MicrophoneInterop(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./Components/Workspace/AssistantPanel.razor.js";
    private IJSObjectReference? module;
    private async ValueTask<IJSObjectReference> ModuleAsync() => module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
    public async Task<IReadOnlyList<MicrophoneDevice>> ListDevicesAsync() => await (await ModuleAsync()).InvokeAsync<IReadOnlyList<MicrophoneDevice>>("listMicrophones");
    public async Task<BrowserSpeechCapability> GetBrowserSpeechCapabilityAsync() => await (await ModuleAsync()).InvokeAsync<BrowserSpeechCapability>("getBrowserSpeechCapability");
    public async Task StartBrowserSpeechAsync(string language, object? dotNetReference, string? selectedDeviceId, ElementReference composerInput) => await (await ModuleAsync()).InvokeVoidAsync("startBrowserSpeech", language, dotNetReference, selectedDeviceId, composerInput);
    public async Task<string> StopBrowserSpeechAsync() => await (await ModuleAsync()).InvokeAsync<string>("stopBrowserSpeech");
    public async Task CancelBrowserSpeechAsync() => await (await ModuleAsync()).InvokeVoidAsync("cancelBrowserSpeech");
    public async Task StartGeminiLiveAsync(string token, string language, object? dotNetReference, string? selectedDeviceId, ElementReference composerInput) => await (await ModuleAsync()).InvokeVoidAsync("startGeminiLive", token, language, dotNetReference, selectedDeviceId, composerInput);
    public async Task<string> StopGeminiLiveAsync() => await (await ModuleAsync()).InvokeAsync<string>("stopGeminiLive");
    public async Task CancelGeminiLiveAsync() => await (await ModuleAsync()).InvokeVoidAsync("cancelGeminiLive");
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

public sealed record BrowserSpeechCapability(bool Supported, bool SelectedDeviceRoutingSupported);

public static class SpeechInputCatalog
{
    public static string BrowserLanguage(string language) => language == "en" ? "en-US" : "vi-VN";

    public static string NormalizeLanguage(string? language) => language is "vi" or "en" ? language : "auto";
}
