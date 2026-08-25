namespace Crab.Contracts.AI;

/// <summary>
/// Safe, per-turn provenance for an assistant response. It contains only logical
/// capability names, source metadata, and server-owned context references.
/// </summary>
public sealed record ChatEvidence(
    IReadOnlyList<ChatToolObservation> ToolObservations,
    IReadOnlyList<ChatKnowledgeSource> KnowledgeSources,
    CrmContextSnapshot? Context);

/// <summary>
/// A logical capability used while producing a response. Tool arguments and
/// returned CRM/knowledge payloads are intentionally excluded.
/// </summary>
public sealed record ChatToolObservation(
    string Name,
    ChatToolKind Kind,
    bool Succeeded,
    string? ErrorType = null);

/// <summary>Classifies a tool by its CRAB responsibility rather than transport details.</summary>
public enum ChatToolKind
{
    McpCrm,
    Knowledge,
    Presentation
}
