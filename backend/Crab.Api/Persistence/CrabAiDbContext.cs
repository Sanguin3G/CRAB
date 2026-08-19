using Microsoft.EntityFrameworkCore;

namespace Crab.Api.Persistence;

public sealed class CrabAiDbContext(DbContextOptions<CrabAiDbContext> options) : DbContext(options)
{
    public DbSet<AiAuditEventEntity> AiAuditEvents => Set<AiAuditEventEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
