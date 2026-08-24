using Crab.Api.AI;
using Microsoft.EntityFrameworkCore;

namespace Crab.Api.Persistence;

public sealed class PostgresAiAuditStore(
    IDbContextFactory<CrabAiDbContext> contextFactory,
    ILogger<PostgresAiAuditStore> logger) : IAiAuditStore
{
    public async Task RecordAsync(AiAuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
            db.AiAuditEvents.Add(new AiAuditEventEntity
            {
                Id = Guid.NewGuid(),
                ConversationId = auditEvent.ConversationId,
                EventType = auditEvent.EventType,
                OccurredAtUtc = auditEvent.OccurredAtUtc,
                Provider = auditEvent.Provider,
                ModelProfile = auditEvent.ModelProfile,
                ModelId = auditEvent.ModelId,
                ToolName = auditEvent.ToolName,
                DurationMs = auditEvent.DurationMs,
                Success = auditEvent.Success,
                ErrorType = auditEvent.ErrorType,
                ReferenceId = auditEvent.ReferenceId,
                InputTokens = auditEvent.InputTokens,
                OutputTokens = auditEvent.OutputTokens
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(
                exception,
                "AI audit persistence failed. ConversationId={ConversationId}, EventType={EventType}, ToolName={ToolName}",
                auditEvent.ConversationId,
                auditEvent.EventType,
                auditEvent.ToolName);
        }
    }
}
