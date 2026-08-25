namespace Crab.Contracts.AI;

public sealed record ChatResponse(
    Guid ConversationId,
    string Message,
    CrabModelProfile ModelProfile,
    string ModelId,
    ReasoningPreference Reasoning,
    IReadOnlyList<ChatKnowledgeSource>? Sources = null,
    IReadOnlyList<ChatArtifact>? Artifacts = null,
    CrmContextSnapshot? Context = null,
    ChatEvidence? Evidence = null);
