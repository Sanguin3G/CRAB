using Microsoft.JSInterop;

namespace Crab.Web.Services;

public sealed class AssistantConversationSessionInterop(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./Components/Layout/MainLayout.razor.js";
    private IJSObjectReference? module;

    public async Task<Guid?> LoadAsync()
    {
        var currentModule = await GetModuleAsync();
        var value = await currentModule.InvokeAsync<string?>("loadAssistantConversationSession");
        return Guid.TryParse(value, out var conversationId) ? conversationId : null;
    }

    public async Task SaveAsync(Guid conversationId)
    {
        var currentModule = await GetModuleAsync();
        await currentModule.InvokeVoidAsync("saveAssistantConversationSession", conversationId.ToString("D"));
    }

    public async Task ClearAsync()
    {
        var currentModule = await GetModuleAsync();
        await currentModule.InvokeVoidAsync("clearAssistantConversationSession");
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
