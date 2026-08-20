namespace Crab.Contracts.AI;

/// <summary>
/// A traceable source used by accepted knowledge evidence in one chat response.
/// </summary>
public sealed record ChatKnowledgeSource(
    string Title,
    string Reference,
    string? ProductCode,
    string? Category);
