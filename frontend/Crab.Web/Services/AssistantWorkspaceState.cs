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
    public event Action? Changed;

    public Guid? ConversationId { get; private set; }

    public CrabModelProfile ConversationProfile { get; private set; } = CrabModelProfile.Economy;

    public ReasoningPreference ConversationReasoning { get; private set; } = ReasoningPreference.Automatic;

    /// <summary>
    /// The record explicitly selected in Customer Workspace. This is UI state,
    /// not agent conversation context, and exists so convenience prompts can
    /// name the selected customer without silently assigning CRM references.
    /// </summary>
    public WorkspaceCustomerReference? WorkspaceCustomer { get; private set; }

    /// <summary>
    /// Server-projected references from the current CRAB conversation. This is
    /// intentionally separate from the workspace customer selection: the API
    /// conversation context is the source of truth for the assistant rail.
    /// </summary>
    public CrmContextSnapshot? Context { get; private set; }

    public List<AssistantMessage> Messages { get; } = [];

    private Dictionary<Guid, AssistantArtifactActionState> ArtifactActions { get; } = [];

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
        NotifyChanged();
    }

    public void StartNewConversation(UserPreferences preferences)
    {
        ConversationId = null;
        Messages.Clear();
        ArtifactActions.Clear();
        Context = null;
        ConversationProfile = preferences.DefaultModel;
        ConversationReasoning = preferences.Reasoning;
        IsInitialized = true;
        NotifyChanged();
    }

    public AssistantWorkspaceSnapshot CaptureSnapshot() =>
        new(
            ConversationId,
            ConversationProfile,
            ConversationReasoning,
            Context,
            WorkspaceCustomer,
            Messages.ToArray(),
            ArtifactActions.ToDictionary());

    public void RestoreSnapshot(AssistantWorkspaceSnapshot snapshot)
    {
        ConversationId = snapshot.ConversationId;
        ConversationProfile = snapshot.ConversationProfile;
        ConversationReasoning = snapshot.ConversationReasoning;
        Context = snapshot.Context;
        WorkspaceCustomer = snapshot.WorkspaceCustomer;
        Messages.Clear();
        Messages.AddRange(snapshot.Messages);
        ArtifactActions.Clear();
        foreach (var (artifactId, actionState) in snapshot.ArtifactActions)
        {
            ArtifactActions[artifactId] = actionState;
        }

        IsInitialized = true;
        NotifyChanged();
    }

    public void SetConversationId(Guid conversationId)
    {
        ConversationId = conversationId;
        NotifyChanged();
    }

    public void SetWorkspaceCustomer(CustomerDetails? customer)
    {
        WorkspaceCustomer = customer is null
            ? null
            : new WorkspaceCustomerReference(customer.Id, customer.FullName);
        NotifyChanged();
    }

    public void ClearWorkspaceCustomer()
    {
        if (WorkspaceCustomer is null)
        {
            return;
        }

        WorkspaceCustomer = null;
        NotifyChanged();
    }

    public void AddUserMessage(string text)
    {
        Messages.Add(AssistantMessage.User(text, ConversationProfile, ConversationReasoning));
        NotifyChanged();
    }

    public void AddAgentMessage(ChatResponse response)
    {
        Context = response.Context;
        Messages.Add(AssistantMessage.Agent(response));
        NotifyChanged();
    }

    public AssistantArtifactActionState GetArtifactActionState(Guid artifactId) =>
        ArtifactActions.TryGetValue(artifactId, out var state) ? state : AssistantArtifactActionState.Empty;

    public void MarkEmailSent(Guid artifactId, DateTimeOffset sentAtUtc)
    {
        ArtifactActions[artifactId] = GetArtifactActionState(artifactId) with { EmailSentAtUtc = sentAtUtc };
        NotifyChanged();
    }

    public void MarkReminderCreated(Guid artifactId, Guid reminderId)
    {
        ArtifactActions[artifactId] = GetArtifactActionState(artifactId) with { ReminderId = reminderId };
        NotifyChanged();
    }

    private void NotifyChanged() => Changed?.Invoke();
}

public sealed record AssistantArtifactActionState(DateTimeOffset? EmailSentAtUtc, Guid? ReminderId)
{
    public static AssistantArtifactActionState Empty { get; } = new(null, null);

    public bool IsEmailSent => EmailSentAtUtc is not null;

    public bool IsReminderCreated => ReminderId is not null;
}

public sealed record AssistantWorkspaceSnapshot(
    Guid? ConversationId,
    CrabModelProfile ConversationProfile,
    ReasoningPreference ConversationReasoning,
    CrmContextSnapshot? Context,
    WorkspaceCustomerReference? WorkspaceCustomer,
    IReadOnlyList<AssistantMessage> Messages,
    IReadOnlyDictionary<Guid, AssistantArtifactActionState> ArtifactActions);

public sealed record WorkspaceCustomerReference(string Id, string FullName);

public sealed record AssistantMessage(
    Guid Id,
    bool IsUser,
    string Text,
    CrabModelProfile ModelProfile,
    ReasoningPreference Reasoning,
    string? ModelId,
    IReadOnlyList<ChatKnowledgeSource> Sources,
    IReadOnlyList<ChatArtifact> Artifacts,
    ChatEvidence? Evidence)
{
    public static AssistantMessage User(
        string text,
        CrabModelProfile modelProfile,
        ReasoningPreference reasoning) =>
        new(Guid.NewGuid(), true, text, modelProfile, reasoning, null, [], [], null);

    public static AssistantMessage Agent(ChatResponse response) =>
        new(
            Guid.NewGuid(),
            false,
            response.Message,
            response.ModelProfile,
            response.Reasoning,
            response.ModelId,
            response.Sources ?? [],
            response.Artifacts ?? [],
            response.Evidence);
}
