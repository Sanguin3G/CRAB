namespace Crab.Api.Productivity;

public sealed class UnavailableApprovedEmailActionStore : IApprovedEmailActionStore
{
    public Task<ApprovedEmailActionClaim> BeginAsync(
        Guid conversationId,
        Guid artifactId,
        string? customerId,
        CancellationToken cancellationToken = default) =>
        Task.FromException<ApprovedEmailActionClaim>(new ApprovedEmailActionUnavailableException(
            "Approved email delivery requires the configured CRAB PostgreSQL store."));

    public Task MarkSentAsync(
        Guid actionId,
        DateTimeOffset sentAtUtc,
        CancellationToken cancellationToken = default) =>
        Task.FromException(new ApprovedEmailActionUnavailableException(
            "Approved email delivery requires the configured CRAB PostgreSQL store."));

    public Task MarkFailedAsync(Guid actionId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
