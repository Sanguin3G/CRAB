using Crab.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crab.Api.Productivity;

public sealed class PostgresApprovedEmailActionStore(
    IDbContextFactory<CrabAiDbContext> contextFactory,
    TimeProvider timeProvider) : IApprovedEmailActionStore
{
    public async Task<ApprovedEmailActionClaim> BeginAsync(
        Guid conversationId,
        Guid artifactId,
        string? customerId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.ApprovedEmailActions.SingleOrDefaultAsync(
            item => item.ConversationId == conversationId && item.ArtifactId == artifactId,
            cancellationToken);

        if (existing is not null)
        {
            return await ClaimExistingAsync(db, existing, cancellationToken);
        }

        var now = timeProvider.GetUtcNow();
        var action = new ApprovedEmailActionEntity
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            ArtifactId = artifactId,
            CustomerId = customerId,
            Status = ApprovedEmailActionStatus.Sending,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.ApprovedEmailActions.Add(action);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new ApprovedEmailActionClaim(action.Id, null);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            existing = await db.ApprovedEmailActions.SingleOrDefaultAsync(
                item => item.ConversationId == conversationId && item.ArtifactId == artifactId,
                cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return await ClaimExistingAsync(db, existing, cancellationToken);
        }
    }

    public async Task MarkSentAsync(
        Guid actionId,
        DateTimeOffset sentAtUtc,
        CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var action = await db.ApprovedEmailActions.SingleOrDefaultAsync(
            item => item.Id == actionId,
            cancellationToken) ?? throw new InvalidOperationException("The approved email action was not found.");

        action.Status = ApprovedEmailActionStatus.Sent;
        action.SentAtUtc = sentAtUtc;
        action.UpdatedAtUtc = sentAtUtc;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkFailedAsync(Guid actionId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var action = await db.ApprovedEmailActions.SingleOrDefaultAsync(
            item => item.Id == actionId,
            cancellationToken);
        if (action is null || action.Status == ApprovedEmailActionStatus.Sent)
        {
            return;
        }

        action.Status = ApprovedEmailActionStatus.Failed;
        action.UpdatedAtUtc = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<ApprovedEmailActionClaim> ClaimExistingAsync(
        CrabAiDbContext db,
        ApprovedEmailActionEntity action,
        CancellationToken cancellationToken)
    {
        if (action.Status == ApprovedEmailActionStatus.Sent)
        {
            return new ApprovedEmailActionClaim(action.Id, action.SentAtUtc);
        }

        if (action.Status == ApprovedEmailActionStatus.Sending)
        {
            throw new ApprovedEmailActionInProgressException("This approved email is already being sent.");
        }

        action.Status = ApprovedEmailActionStatus.Sending;
        action.UpdatedAtUtc = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return new ApprovedEmailActionClaim(action.Id, null);
    }
}
