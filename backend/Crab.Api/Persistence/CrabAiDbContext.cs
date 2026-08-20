using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;

namespace Crab.Api.Persistence;

public sealed class CrabAiDbContext(DbContextOptions<CrabAiDbContext> options) : DbContext(options)
{
    public DbSet<AiAuditEventEntity> AiAuditEvents => Set<AiAuditEventEntity>();

    public DbSet<KnowledgeDocumentEntity> KnowledgeDocuments => Set<KnowledgeDocumentEntity>();

    public DbSet<KnowledgeChunkEntity> KnowledgeChunks => Set<KnowledgeChunkEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");

        var entity = modelBuilder.Entity<AiAuditEventEntity>();
        entity.ToTable("ai_audit_events");
        entity.HasKey(auditEvent => auditEvent.Id);
        entity.Property(auditEvent => auditEvent.EventType).HasMaxLength(32).IsRequired();
        entity.Property(auditEvent => auditEvent.Provider).HasMaxLength(64);
        entity.Property(auditEvent => auditEvent.ModelProfile).HasMaxLength(32);
        entity.Property(auditEvent => auditEvent.ModelId).HasMaxLength(128);
        entity.Property(auditEvent => auditEvent.ToolName).HasMaxLength(128);
        entity.Property(auditEvent => auditEvent.ErrorType).HasMaxLength(256);
        entity.HasIndex(auditEvent => auditEvent.ConversationId);
        entity.HasIndex(auditEvent => auditEvent.OccurredAtUtc);

        var document = modelBuilder.Entity<KnowledgeDocumentEntity>();
        document.ToTable("knowledge_documents");
        document.HasKey(knowledgeDocument => knowledgeDocument.Id);
        document.Property(knowledgeDocument => knowledgeDocument.SourceKey).HasMaxLength(200).IsRequired();
        document.Property(knowledgeDocument => knowledgeDocument.Title).HasMaxLength(300).IsRequired();
        document.Property(knowledgeDocument => knowledgeDocument.SourceReference).HasMaxLength(500).IsRequired();
        document.Property(knowledgeDocument => knowledgeDocument.Category).HasMaxLength(100);
        document.Property(knowledgeDocument => knowledgeDocument.ProductCode).HasMaxLength(100);
        document.Property(knowledgeDocument => knowledgeDocument.Version).HasMaxLength(50);
        document.Property(knowledgeDocument => knowledgeDocument.ContentHash).HasMaxLength(64).IsRequired();
        document.Property(knowledgeDocument => knowledgeDocument.EmbeddingModel).HasMaxLength(128).IsRequired();
        document.Property(knowledgeDocument => knowledgeDocument.EmbeddingDimensions).IsRequired();
        document.Property(knowledgeDocument => knowledgeDocument.CreatedAtUtc).IsRequired();
        document.Property(knowledgeDocument => knowledgeDocument.UpdatedAtUtc).IsRequired();
        document.HasIndex(knowledgeDocument => knowledgeDocument.SourceKey).IsUnique();
        document.HasIndex(knowledgeDocument => knowledgeDocument.Category);
        document.HasIndex(knowledgeDocument => knowledgeDocument.ProductCode);

        var chunk = modelBuilder.Entity<KnowledgeChunkEntity>();
        chunk.ToTable("knowledge_chunks");
        chunk.HasKey(knowledgeChunk => knowledgeChunk.Id);
        chunk.Property(knowledgeChunk => knowledgeChunk.Heading).HasMaxLength(300);
        chunk.Property(knowledgeChunk => knowledgeChunk.Content).IsRequired();
        chunk.Property(knowledgeChunk => knowledgeChunk.Embedding).HasColumnType("vector(768)").IsRequired();
        chunk.Property(knowledgeChunk => knowledgeChunk.CreatedAtUtc).IsRequired();
        chunk.HasIndex(knowledgeChunk => new { knowledgeChunk.DocumentId, knowledgeChunk.ChunkIndex }).IsUnique();
        chunk.HasIndex(knowledgeChunk => knowledgeChunk.DocumentId);
        chunk.HasOne(knowledgeChunk => knowledgeChunk.Document)
            .WithMany(knowledgeDocument => knowledgeDocument.Chunks)
            .HasForeignKey(knowledgeChunk => knowledgeChunk.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AiAuditEventEntity
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public string EventType { get; set; } = string.Empty;

    public DateTimeOffset OccurredAtUtc { get; set; }

    public string? Provider { get; set; }

    public string? ModelProfile { get; set; }

    public string? ModelId { get; set; }

    public string? ToolName { get; set; }

    public long? DurationMs { get; set; }

    public bool Success { get; set; }

    public string? ErrorType { get; set; }

    public int? InputTokens { get; set; }

    public int? OutputTokens { get; set; }
}
