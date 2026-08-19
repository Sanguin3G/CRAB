namespace Crab.Api.AI;

public sealed class NullAiAuditStore : IAiAuditStore
{
    public Task RecordAsync(AiAuditEvent auditEvent, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
