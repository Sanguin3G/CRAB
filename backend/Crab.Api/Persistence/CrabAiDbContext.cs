using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;
using Crab.Contracts.Evaluation;
using Crab.Contracts.Reminders;

namespace Crab.Api.Persistence;

public sealed class CrabAiDbContext(DbContextOptions<CrabAiDbContext> options) : DbContext(options)
{
    public DbSet<AiAuditEventEntity> AiAuditEvents => Set<AiAuditEventEntity>();

    public DbSet<KnowledgeDocumentEntity> KnowledgeDocuments => Set<KnowledgeDocumentEntity>();

    public DbSet<KnowledgeChunkEntity> KnowledgeChunks => Set<KnowledgeChunkEntity>();

    public DbSet<RmReminderEntity> RmReminders => Set<RmReminderEntity>();

    public DbSet<ApprovedEmailActionEntity> ApprovedEmailActions => Set<ApprovedEmailActionEntity>();

    public DbSet<DraftMeasurementRunEntity> DraftMeasurementRuns => Set<DraftMeasurementRunEntity>();

    public DbSet<DraftScenarioMeasurementEntity> DraftScenarioMeasurements => Set<DraftScenarioMeasurementEntity>();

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
        entity.Property(auditEvent => auditEvent.ReferenceId).HasMaxLength(128);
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

        var reminder = modelBuilder.Entity<RmReminderEntity>();
        reminder.ToTable("rm_reminders");
        reminder.HasKey(item => item.Id);
        reminder.Property(item => item.OwnerId).HasMaxLength(128).IsRequired();
        reminder.Property(item => item.ConversationId).IsRequired();
        reminder.Property(item => item.ArtifactId).IsRequired();
        reminder.Property(item => item.CustomerId).HasMaxLength(128);
        reminder.Property(item => item.OpportunityId).HasMaxLength(128);
        reminder.Property(item => item.CampaignId).HasMaxLength(128);
        reminder.Property(item => item.Title).HasMaxLength(300).IsRequired();
        reminder.Property(item => item.Note).HasMaxLength(2000);
        reminder.Property(item => item.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        reminder.Property(item => item.DueAtUtc).IsRequired();
        reminder.Property(item => item.CreatedAtUtc).IsRequired();
        reminder.HasIndex(item => new { item.OwnerId, item.Status, item.DueAtUtc });
        reminder.HasIndex(item => new { item.OwnerId, item.ConversationId, item.ArtifactId }).IsUnique();

        var emailAction = modelBuilder.Entity<ApprovedEmailActionEntity>();
        emailAction.ToTable("approved_email_actions");
        emailAction.HasKey(item => item.Id);
        emailAction.Property(item => item.CustomerId).HasMaxLength(128);
        emailAction.Property(item => item.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        emailAction.Property(item => item.CreatedAtUtc).IsRequired();
        emailAction.Property(item => item.UpdatedAtUtc).IsRequired();
        emailAction.HasIndex(item => new { item.ConversationId, item.ArtifactId }).IsUnique();

        var measurementRun = modelBuilder.Entity<DraftMeasurementRunEntity>();
        measurementRun.ToTable("draft_measurement_runs");
        measurementRun.HasKey(item => item.Id);
        measurementRun.Property(item => item.BenchmarkVersion).HasMaxLength(64).IsRequired();
        measurementRun.Property(item => item.ParticipantLabel).HasMaxLength(128).IsRequired();
        measurementRun.Property(item => item.ParticipantAlias).HasMaxLength(128);
        measurementRun.Property(item => item.ParticipantType).HasConversion<string>().HasMaxLength(32).IsRequired();
        measurementRun.Property(item => item.CaptureMethod).HasConversion<string>().HasMaxLength(32).IsRequired();
        measurementRun.Property(item => item.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        measurementRun.Property(item => item.StandardWordsPerMinute).IsRequired();
        measurementRun.Property(item => item.CreatedAtUtc).IsRequired();
        measurementRun.Property(item => item.Version).IsConcurrencyToken();
        measurementRun.HasIndex(item => new { item.BenchmarkVersion, item.CreatedAtUtc });

        var scenarioMeasurement = modelBuilder.Entity<DraftScenarioMeasurementEntity>();
        scenarioMeasurement.ToTable("draft_scenario_measurements");
        scenarioMeasurement.HasKey(item => item.Id);
        scenarioMeasurement.Property(item => item.ScenarioId).HasMaxLength(64).IsRequired();
        scenarioMeasurement.Property(item => item.ManualTimingJson);
        scenarioMeasurement.Property(item => item.CrabTimingJson);
        scenarioMeasurement.HasIndex(item => new { item.RunId, item.ScenarioId }).IsUnique();
        scenarioMeasurement.HasOne(item => item.Run)
            .WithMany(item => item.Scenarios)
            .HasForeignKey(item => item.RunId)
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

    public string? ReferenceId { get; set; }

    public int? InputTokens { get; set; }

    public int? OutputTokens { get; set; }
}

public sealed class RmReminderEntity
{
    public Guid Id { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public Guid ConversationId { get; set; }

    public Guid ArtifactId { get; set; }

    public string? CustomerId { get; set; }

    public string? OpportunityId { get; set; }

    public string? CampaignId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Note { get; set; }

    public DateTimeOffset DueAtUtc { get; set; }

    public ReminderStatus Status { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }
}

public enum ApprovedEmailActionStatus
{
    Sending,
    Sent,
    Failed
}

/// <summary>
/// Metadata-only delivery ledger for one explicitly approved email artifact.
/// It deliberately excludes recipient, subject, body, and SMTP response data.
/// </summary>
public sealed class ApprovedEmailActionEntity
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public Guid ArtifactId { get; set; }

    public string? CustomerId { get; set; }

    public ApprovedEmailActionStatus Status { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public DateTimeOffset? SentAtUtc { get; set; }
}

/// <summary>Mutable, metadata-only evidence for a repeatable drafting-time measurement run.</summary>
public sealed class DraftMeasurementRunEntity
{
    public Guid Id { get; set; }

    public string BenchmarkVersion { get; set; } = string.Empty;

    public string ParticipantLabel { get; set; } = string.Empty;

    public string? ParticipantAlias { get; set; }

    public DraftMeasurementParticipantType ParticipantType { get; set; }

    public DraftMeasurementCaptureMethod CaptureMethod { get; set; }

    public int StandardWordsPerMinute { get; set; }

    public DraftMeasurementRunStatus Status { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public DateTimeOffset? PublishedAtUtc { get; set; }

    public int Version { get; set; }

    public List<DraftScenarioMeasurementEntity> Scenarios { get; set; } = [];
}

/// <summary>Per-scenario aggregate timing JSON. No keystrokes, clipboard content, or draft content is recorded.</summary>
public sealed class DraftScenarioMeasurementEntity
{
    public Guid Id { get; set; }

    public Guid RunId { get; set; }

    public DraftMeasurementRunEntity Run { get; set; } = null!;

    public string ScenarioId { get; set; } = string.Empty;

    public string? ManualTimingJson { get; set; }

    public string? CrabTimingJson { get; set; }
}
