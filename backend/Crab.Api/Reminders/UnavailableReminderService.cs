using Crab.Contracts.Reminders;

namespace Crab.Api.Reminders;

public sealed class UnavailableReminderService : IReminderService
{
    public Task<ReminderSummary> CreateAsync(ReminderCreateCommand command, CancellationToken cancellationToken = default) =>
        Task.FromException<ReminderSummary>(new ReminderUnavailableException("Reminder persistence is not configured."));

    public Task<IReadOnlyList<ReminderSummary>> ListActiveAsync(CancellationToken cancellationToken = default) =>
        Task.FromException<IReadOnlyList<ReminderSummary>>(new ReminderUnavailableException("Reminder persistence is not configured."));

    public Task<IReadOnlyList<ReminderSummary>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromException<IReadOnlyList<ReminderSummary>>(new ReminderUnavailableException("Reminder persistence is not configured."));

    public Task<ReminderSummary?> CompleteAsync(Guid reminderId, CancellationToken cancellationToken = default) =>
        Task.FromException<ReminderSummary?>(new ReminderUnavailableException("Reminder persistence is not configured."));

    public Task<ReminderSummary?> ReopenAsync(Guid reminderId, CancellationToken cancellationToken = default) =>
        Task.FromException<ReminderSummary?>(new ReminderUnavailableException("Reminder persistence is not configured."));

    public Task<ReminderSummary?> UpdateAsync(Guid reminderId, ReminderUpdateCommand command, CancellationToken cancellationToken = default) =>
        Task.FromException<ReminderSummary?>(new ReminderUnavailableException("Reminder persistence is not configured."));
}

public sealed class ReminderUnavailableException(string message) : Exception(message);
