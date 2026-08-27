namespace Crab.Contracts.Knowledge;

public sealed record KnowledgeDocumentCatalogItem(
    Guid Id,
    string SourceKey,
    string Title,
    string? Category,
    string? ProductCode,
    string? Version,
    string SourceReference,
    string Preview,
    int ChunkCount,
    DateTimeOffset UpdatedAtUtc);
