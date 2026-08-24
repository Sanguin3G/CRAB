using Crab.Api.AI;
using Crab.Api.Configuration;
using Crab.Api.Persistence;
using Crab.Contracts.Reminders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Crab.Api.Reminders;

public sealed class ReminderService(
    IDbContextFactory<CrabAiDbContext> contextFactory,
    IOptions<ProductivityOptions> options,
    IAiAuditStore auditStore,
    TimeProvider timeProvider) : IReminderService
{
    private readonly ProductivityOptions options = options.Value;

    public async Task<ReminderSummary> CreateAsync(
        ReminderCreateCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Title))
        {
            throw new ReminderValidationException("Reminder title must not be blank.");
        }

        var now = timeProvider.GetUtcNow();
        if (command.DueAtUtc <= now)
        {
            throw new ReminderValidationException("Reminder due time must be in the future.");
        }

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.RmReminders.SingleOrDefaultAsync(
            item => item.OwnerId == options.OwnerId &&
                    item.ConversationId == command.ConversationId &&
                    item.ArtifactId == command.ArtifactId,
            cancellationToken);
        if (existing is not null)
        {
            return ToSummary(existing);
        }

        var reminder = new RmReminderEntity
        {
            Id = Guid.NewGuid(),
            OwnerId = options.OwnerId,
            ConversationId = command.ConversationId,
            ArtifactId = command.ArtifactId,
            CustomerId = command.CustomerId,
            OpportunityId = command.OpportunityId,
            CampaignId = command.CampaignId,
            Title = command.Title,
            Note = command.Note,
            DueAtUtc = command.DueAtUtc.ToUniversalTime(),
            Status = ReminderStatus.Active,
            CreatedAtUtc = now
        };

        db.RmReminders.Add(reminder);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            existing = await db.RmReminders.SingleOrDefaultAsync(
                item => item.OwnerId == options.OwnerId &&
                        item.ConversationId == command.ConversationId &&
                        item.ArtifactId == command.ArtifactId,
                cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return ToSummary(existing);
        }

        await auditStore.RecordAsync(
            new AiAuditEvent(
                command.ConversationId,
                "reminder_created",
                now,
                Provider: "crab",
                ToolName: "approved_reminder",
                Success: true,
                ReferenceId: reminder.Id.ToString("D")),
            cancellationToken);

        return ToSummary(reminder);
    }

    public async Task<IReadOnlyList<ReminderSummary>> ListActiveAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.RmReminders
            .AsNoTracking()
            .Where(reminder => reminder.OwnerId == options.OwnerId && reminder.Status == ReminderStatus.Active)
            .OrderBy(reminder => reminder.DueAtUtc)
            .Select(reminder => new ReminderSummary(
                reminder.Id,
                reminder.OwnerId,
                reminder.CustomerId,
                reminder.OpportunityId,
                reminder.CampaignId,
                reminder.Title,
                reminder.Note,
                reminder.DueAtUtc,
                reminder.Status,
                reminder.CreatedAtUtc,
                reminder.CompletedAtUtc))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<ReminderSummary?> CompleteAsync(Guid reminderId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var reminder = await db.RmReminders.SingleOrDefaultAsync(
            item => item.Id == reminderId && item.OwnerId == options.OwnerId,
            cancellationToken);
        if (reminder is null)
        {
            return null;
        }

        if (reminder.Status == ReminderStatus.Active)
        {
            var completedAtUtc = timeProvider.GetUtcNow();
            reminder.Status = ReminderStatus.Completed;
            reminder.CompletedAtUtc = completedAtUtc;
            await db.SaveChangesAsync(cancellationToken);

            await auditStore.RecordAsync(
                new AiAuditEvent(
                    Guid.Empty,
                    "reminder_completed",
                    completedAtUtc,
                    Provider: "crab",
                    ToolName: "approved_reminder",
                    Success: true,
                    ReferenceId: reminder.Id.ToString("D")),
                cancellationToken);
        }

        return ToSummary(reminder);
    }

    private static ReminderSummary ToSummary(RmReminderEntity reminder) =>
        new(
            reminder.Id,
            reminder.OwnerId,
            reminder.CustomerId,
            reminder.OpportunityId,
            reminder.CampaignId,
            reminder.Title,
            reminder.Note,
            reminder.DueAtUtc,
            reminder.Status,
            reminder.CreatedAtUtc,
            reminder.CompletedAtUtc);
}

public sealed class ReminderValidationException(string message) : Exception(message);
