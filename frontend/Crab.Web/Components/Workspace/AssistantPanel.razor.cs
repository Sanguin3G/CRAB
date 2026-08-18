using Crab.Contracts.AI;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Crab.Web.Components.Workspace;

public partial class AssistantPanel : IAsyncDisposable
{
    private static readonly IReadOnlyList<CrabModelProfile> profiles =
    [
        CrabModelProfile.Economy,
        CrabModelProfile.Demo
    ];

    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    private readonly CancellationTokenSource lifetimeCts = new();
    private readonly ChatComposerModel composer = new();
    private readonly List<AssistantMessage> messages = [];
    private CrabModelProfile selectedProfile = CrabModelProfile.Economy;
    private Guid? conversationId;
    private string? errorMessage;
    private bool isSending;

    private async Task SubmitAsync(EditContext _)
    {
        if (isSending || string.IsNullOrWhiteSpace(composer.Message))
        {
            return;
        }

        var message = composer.Message.Trim();
        composer.Message = string.Empty;
        errorMessage = null;
        isSending = true;
        messages.Add(AssistantMessage.User(message));

        try
        {
            var response = await CrabApiClient.SendChatAsync(
                new ChatRequest
                {
                    ConversationId = conversationId,
                    Message = message,
                    ModelProfile = selectedProfile
                },
                lifetimeCts.Token);

            conversationId = response.ConversationId;
            messages.Add(AssistantMessage.Agent(response));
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

    private Task ResetConversationAsync()
    {
        if (isSending)
        {
            return Task.CompletedTask;
        }

        conversationId = null;
        messages.Clear();
        composer.Message = string.Empty;
        errorMessage = null;
        return InvokeAsync(StateHasChanged);
    }

    private static string ProfileLabel(CrabModelProfile profile) =>
        profile switch
        {
            CrabModelProfile.Economy => "Economy · Gemini 3.5 Flash-Lite",
            CrabModelProfile.Demo => "Demo · Gemini 3.6 Flash",
            _ => "Unavailable profile"
        };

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

    private sealed record AssistantMessage(
        Guid Id,
        bool IsUser,
        string Text,
        CrabModelProfile ModelProfile,
        string? ModelId)
    {
        public static AssistantMessage User(string text) =>
            new(Guid.NewGuid(), true, text, CrabModelProfile.Economy, null);

        public static AssistantMessage Agent(ChatResponse response) =>
            new(Guid.NewGuid(), false, response.Message, response.ModelProfile, response.ModelId);
    }
}
