using Crab.Contracts.AI;
using Crab.Contracts.Customers;
using Crab.Web.ApiClients;
using Crab.Web.Configuration;
using Crab.Web.Preferences;
using Crab.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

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
    private readonly AssistantComposerState composer = new();
    private string? errorMessage;
    private string? retryMessage;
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

    private async Task SubmitAsync()
    {
        if (!composer.TryBeginSend(out var message))
        {
            return;
        }

        await Preferences.EnsureLoadedAsync();
        if (!preferencesLoaded)
        {
            ConversationState.Initialize(Preferences.Current);
            preferencesLoaded = true;
        }

        await SendMessageAsync(message, addUserMessage: true);
    }

    private async Task RetryAsync()
    {
        if (!composer.TryBeginRetry(retryMessage, out var message))
        {
            return;
        }

        await SendMessageAsync(message, addUserMessage: false);
    }

    private async Task SendMessageAsync(string message, bool addUserMessage)
    {
        errorMessage = null;
        if (addUserMessage)
        {
            ConversationState.AddUserMessage(message);
        }

        await InvokeAsync(StateHasChanged);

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
            retryMessage = null;
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            retryMessage = message;
            errorMessage = "The assistant could not complete that request. Your current CRM context has been preserved. Check that Crab.Api and Gemini are available, then retry.";
        }
        finally
        {
            composer.CompleteSend();
            await InvokeAsync(StateHasChanged);
        }
    }

    private Task UsePromptAsync(string prompt)
    {
        composer.Message = prompt;
        return InvokeAsync(StateHasChanged);
    }

    private void UpdateMessage(ChangeEventArgs eventArgs) =>
        composer.Message = eventArgs.Value?.ToString() ?? string.Empty;

    private Task ResetConversationAsync()
    {
        if (composer.IsBusy)
        {
            return Task.CompletedTask;
        }

        ConversationState.StartNewConversation(Preferences.Current);
        composer.Message = string.Empty;
        errorMessage = null;
        retryMessage = null;
        return InvokeAsync(StateHasChanged);
    }

    private static string ProfileLabel(CrabModelProfile profile) => CrabModelProfileCatalog.Label(profile);

    private static string ProfileName(CrabModelProfile profile) => CrabModelProfileCatalog.ProfileName(profile);

    private static string ProviderModelLabel(CrabModelProfile profile) => CrabModelProfileCatalog.ProviderModelLabel(profile);

    private static string ReasoningLabel(ReasoningPreference preference) =>
        preference == ReasoningPreference.Automatic ? "Automatic" : preference.ToString();

    private static string SourceSummary(ChatKnowledgeSource source)
    {
        var category = source.Category?.ToLowerInvariant() switch
        {
            "insurance" => "Insurance product",
            "insurance-guidance" => "Suitability guidance",
            "term-deposit" => "Term deposit product",
            _ => "Knowledge guidance"
        };

        return string.IsNullOrWhiteSpace(source.ProductCode)
            ? category
            : $"{category} · {source.ProductCode}";
    }

    private static string ContextLabel(CrmContextReference reference) =>
        string.IsNullOrWhiteSpace(reference.DisplayName)
            ? reference.Id
            : $"{reference.DisplayName} · {reference.Id}";

    public ValueTask DisposeAsync()
    {
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
        return ValueTask.CompletedTask;
    }
}
