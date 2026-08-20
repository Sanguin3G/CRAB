using Pgvector;

namespace Crab.Api.Persistence;

public sealed class KnowledgeChunkEntity
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }

    public int ChunkIndex { get; set; }

    public string? Heading { get; set; }

    public string Content { get; set; } = string.Empty;

    public Vector Embedding { get; set; } = null!;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public KnowledgeDocumentEntity Document { get; set; } = null!;
}
