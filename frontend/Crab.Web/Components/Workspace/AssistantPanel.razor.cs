using Crab.Contracts.AI;
using Crab.Contracts.Customers;
using Crab.Web.ApiClients;
using Crab.Web.Configuration;
using Crab.Web.Preferences;
using Crab.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Crab.Web.Components.Workspace;

public partial class AssistantPanel : IAsyncDisposable
{
    private static readonly IReadOnlyList<string> suggestedPrompts =
    [
        "Cho tôi xem Nguyễn Văn An.",
        "Anh ấy đang ở chiến dịch nào?",
        "Có những cơ hội nào đang mở?"
    ];

    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    [Inject]
    private UserPreferencesService Preferences { get; set; } = null!;

    [Inject]
    private AssistantWorkspaceState ConversationState { get; set; } = null!;

    [Parameter]
    public AssistantLayoutMode LayoutMode { get; set; } = AssistantLayoutMode.Docked;

    [Parameter]
    public CustomerDetails? ActiveCustomer { get; set; }

    [Parameter]
    public EventCallback<AssistantLayoutMode> OnLayoutModeChanged { get; set; }

    private readonly CancellationTokenSource lifetimeCts = new();
    private readonly ChatComposerModel composer = new();
    private string? errorMessage;
    private bool isSending;
    private bool preferencesLoaded;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        await Preferences.EnsureLoadedAsync();
        ConversationState.Initialize(Preferences.Current);
        preferencesLoaded = true;
        await InvokeAsync(StateHasChanged);
    }

    private async Task SubmitAsync(EditContext _)
    {
        if (isSending || string.IsNullOrWhiteSpace(composer.Message))
        {
            return;
        }

        await Preferences.EnsureLoadedAsync();
        if (!preferencesLoaded)
        {
            ConversationState.Initialize(Preferences.Current);
            preferencesLoaded = true;
        }

        var message = composer.Message.Trim();
        composer.Message = string.Empty;
        errorMessage = null;
        isSending = true;
        ConversationState.AddUserMessage(message);

        try
        {
            var response = await CrabApiClient.SendChatAsync(
                new ChatRequest
                {
                    ConversationId = ConversationState.ConversationId,
                    Message = message,
                    ModelProfile = ConversationState.ConversationProfile,
                    Reasoning = ConversationState.ConversationReasoning
                },
                lifetimeCts.Token);

            ConversationState.SetConversationId(response.ConversationId);
            ConversationState.AddAgentMessage(response);
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            errorMessage = "The assistant could not complete that request. Check that Crab.Api is running and that Gemini is configured, then retry.";
        }
        finally
        {
            isSending = false;
        }
    }

    private Task UsePromptAsync(string prompt)
    {
        composer.Message = prompt;
        return InvokeAsync(StateHasChanged);
    }

    private Task ResetConversationAsync()
    {
        if (isSending)
        {
            return Task.CompletedTask;
        }

        ConversationState.StartNewConversation(Preferences.Current);
        composer.Message = string.Empty;
        errorMessage = null;
        return InvokeAsync(StateHasChanged);
    }

    private static string ProfileLabel(CrabModelProfile profile) => CrabModelProfileCatalog.Label(profile);

    private static string ProfileName(CrabModelProfile profile) => CrabModelProfileCatalog.ProfileName(profile);

    private static string ProviderModelLabel(CrabModelProfile profile) => CrabModelProfileCatalog.ProviderModelLabel(profile);

    private static string ReasoningLabel(ReasoningPreference preference) =>
        preference == ReasoningPreference.Automatic ? "Automatic" : preference.ToString();

    public ValueTask DisposeAsync()
    {
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
        return ValueTask.CompletedTask;
    }

    private sealed class ChatComposerModel
    {
        public string Message { get; set; } = string.Empty;
    }
}
