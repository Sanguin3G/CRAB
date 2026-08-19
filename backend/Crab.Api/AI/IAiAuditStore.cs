namespace Crab.Api.AI;

public interface IAiAuditStore
{
    Task RecordAsync(AiAuditEvent auditEvent, CancellationToken cancellationToken = default);
}
