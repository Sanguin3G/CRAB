using Crab.Contracts.AI;
using Crab.Contracts.Customers;
using Crab.Web.Preferences;

namespace Crab.Web.Services;

/// <summary>
/// Holds the presentation state that must survive navigation between the CRM
/// workspace and the assistant-first intelligence workspace.
/// </summary>
public sealed class AssistantWorkspaceState
{
    public Guid? ConversationId { get; private set; }

    public CrabModelProfile ConversationProfile { get; private set; } = CrabModelProfile.Economy;

    public ReasoningPreference ConversationReasoning { get; private set; } = ReasoningPreference.Automatic;

    public CustomerDetails? ActiveCustomer { get; private set; }

    /// <summary>
    /// Server-projected references from the current CRAB conversation. This is
    /// intentionally separate from the workspace customer selection: the API
    /// conversation context is the source of truth for the assistant rail.
    /// </summary>
    public CrmContextSnapshot? Context { get; private set; }

    public List<AssistantMessage> Messages { get; } = [];

    public bool IsInitialized { get; private set; }

    public void Initialize(UserPreferences preferences)
    {
        if (IsInitialized)
        {
            return;
        }

        ConversationProfile = preferences.DefaultModel;
        ConversationReasoning = preferences.Reasoning;
        Context = null;
        IsInitialized = true;
    }

    public void StartNewConversation(UserPreferences preferences)
    {
        ConversationId = null;
        Messages.Clear();
        Context = null;
        ConversationProfile = preferences.DefaultModel;
        ConversationReasoning = preferences.Reasoning;
        IsInitialized = true;
    }

    public void SetConversationId(Guid conversationId) => ConversationId = conversationId;

    public void SetActiveCustomer(CustomerDetails? customer) => ActiveCustomer = customer;

    public void AddUserMessage(string text) =>
        Messages.Add(AssistantMessage.User(text, ConversationProfile, ConversationReasoning));

    public void AddAgentMessage(ChatResponse response)
    {
        Context = response.Context;
        Messages.Add(AssistantMessage.Agent(response));
    }
}

public sealed record AssistantMessage(
    Guid Id,
    bool IsUser,
    string Text,
    CrabModelProfile ModelProfile,
    ReasoningPreference Reasoning,
    string? ModelId,
    IReadOnlyList<ChatKnowledgeSource> Sources,
    IReadOnlyList<ChatArtifact> Artifacts)
{
    public static AssistantMessage User(
        string text,
        CrabModelProfile modelProfile,
        ReasoningPreference reasoning) =>
        new(Guid.NewGuid(), true, text, modelProfile, reasoning, null, [], []);

    public static AssistantMessage Agent(ChatResponse response) =>
        new(
            Guid.NewGuid(),
            false,
            response.Message,
            response.ModelProfile,
            response.Reasoning,
            response.ModelId,
            response.Sources ?? [],
            response.Artifacts ?? []);
}
