namespace Crab.Api.Productivity;

public interface IApprovedEmailActionStore
{
    Task<ApprovedEmailActionClaim> BeginAsync(
        Guid conversationId,
        Guid artifactId,
        string? customerId,
        CancellationToken cancellationToken = default);

    Task MarkSentAsync(
        Guid actionId,
        DateTimeOffset sentAtUtc,
        CancellationToken cancellationToken = default);

    Task MarkFailedAsync(Guid actionId, CancellationToken cancellationToken = default);
}

public sealed record ApprovedEmailActionClaim(Guid ActionId, DateTimeOffset? SentAtUtc)
{
    public bool WasAlreadySent => SentAtUtc is not null;
}

public sealed class ApprovedEmailActionInProgressException(string message) : Exception(message);

public sealed class ApprovedEmailActionUnavailableException(string message) : Exception(message);
