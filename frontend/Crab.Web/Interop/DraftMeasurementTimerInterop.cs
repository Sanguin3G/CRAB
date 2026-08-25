using Crab.Contracts.Evaluation;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crab.Web.Interop;

/// <summary>Owns browser-side aggregate timing for one editor without sending per-keystroke traffic over the Blazor circuit.</summary>
public sealed class DraftMeasurementTimerInterop(IJSRuntime js) : IAsyncDisposable
{
    internal const string ModulePath = "./Components/Evaluation/MeasurementDraftEditor.razor.js";
    private IJSObjectReference? module;

    public async ValueTask StartAsync(ElementReference editor, DraftMeasurementCondition condition)
    {
        var loadedModule = await GetModuleAsync();
        await loadedModule.InvokeVoidAsync("start", editor, condition.ToString());
    }

    public async ValueTask<DraftMeasurementTimerResult> FinishAsync()
    {
        var loadedModule = await GetModuleAsync();
        return await loadedModule.InvokeAsync<DraftMeasurementTimerResult>("finish");
    }

    public async ValueTask<bool> ConfirmDiscardAsync()
    {
        var loadedModule = await GetModuleAsync();
        return await loadedModule.InvokeAsync<bool>("confirmDiscard");
    }

    public async ValueTask CancelAsync()
    {
        var loadedModule = await GetModuleAsync();
        await loadedModule.InvokeVoidAsync("dispose");
    }

    private ValueTask<IJSObjectReference> GetModuleAsync() =>
        module is null
            ? LoadModuleAsync()
            : ValueTask.FromResult(module);

    private async ValueTask<IJSObjectReference> LoadModuleAsync() =>
        module = await js.InvokeAsync<IJSObjectReference>("import", ModulePath);

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (module is not null)
            {
                await module.InvokeVoidAsync("dispose");
                await module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
        }
    }
}

/// <summary>Aggregate client-side result; no text input or clipboard contents cross the interop boundary.</summary>
public sealed record DraftMeasurementTimerResult(
    long WallClockMilliseconds,
    long ActiveEditingMilliseconds,
    long OffPageMilliseconds,
    bool PasteDetected,
    bool Interrupted,
    IReadOnlyList<DraftMeasurementFieldTiming> FieldTimings);
