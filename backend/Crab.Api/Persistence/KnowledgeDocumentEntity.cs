namespace Crab.Api.Persistence;

public sealed class KnowledgeDocumentEntity
{
    public Guid Id { get; set; }

    public string SourceKey { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string SourceReference { get; set; } = string.Empty;

    public string? Category { get; set; }

    public string? ProductCode { get; set; }

    public string? Version { get; set; }

    public string ContentHash { get; set; } = string.Empty;

    public string EmbeddingModel { get; set; } = string.Empty;

    public int EmbeddingDimensions { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public ICollection<KnowledgeChunkEntity> Chunks { get; set; } = [];
}
