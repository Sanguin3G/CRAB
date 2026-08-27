using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crab.Web.Components.Workspace;

internal sealed class AssistantScrollInterop(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./Components/Workspace/AssistantPanel.razor.js";
    private const string ScrollMethod = "scrollIntoView";
    private const string ScrollToIdMethod = "scrollToId";
    private const string IsNearBottomMethod = "isNearBottom";
    private const string ObserveConversationMethod = "observeConversationScroll";
    private const string ScrollToLatestMethod = "scrollToLatest";
    private const string CopyMethod = "copyText";
    private const string ObserveWorkRailMethod = "observeWorkRailPresentation";
    private const string WorkRailDrawerMethod = "isWorkRailDrawer";
    private const string DisposeMethod = "dispose";

    private IJSObjectReference? module;

    private async ValueTask<IJSObjectReference> GetModuleAsync() =>
        module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);

    public async ValueTask ScrollIntoViewAsync(ElementReference element)
    {
        var currentModule = await GetModuleAsync();
        await currentModule.InvokeVoidAsync(ScrollMethod, element);
    }

    public async ValueTask<bool> ScrollToIdAsync(string id)
    {
        var currentModule = await GetModuleAsync();
        return await currentModule.InvokeAsync<bool>(ScrollToIdMethod, id);
    }

    public async ValueTask<bool> InitializeConversationScrollAsync(
        DotNetObjectReference<AssistantPanel> component,
        ElementReference element)
    {
        var currentModule = await GetModuleAsync();
        await currentModule.InvokeVoidAsync(ObserveConversationMethod, component, element);
        return await currentModule.InvokeAsync<bool>(IsNearBottomMethod, element);
    }

    public async ValueTask ScrollToLatestAsync(ElementReference element)
    {
        var currentModule = await GetModuleAsync();
        await currentModule.InvokeVoidAsync(ScrollToLatestMethod, element);
    }

    public async ValueTask<bool> CopyTextAsync(string text)
    {
        var currentModule = await GetModuleAsync();
        return await currentModule.InvokeAsync<bool>(CopyMethod, text);
    }

    public async ValueTask<bool> InitializeWorkRailPresentationAsync(DotNetObjectReference<AssistantPanel> component)
    {
        var currentModule = await GetModuleAsync();
        var useDrawer = await currentModule.InvokeAsync<bool>(WorkRailDrawerMethod);
        await currentModule.InvokeVoidAsync(ObserveWorkRailMethod, component);
        return useDrawer;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (module is not null)
            {
                await module.InvokeVoidAsync(DisposeMethod);
                await module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
        }
    }
}
