using System.Globalization;
using Crab.Contracts.Reminders;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crab.Web.Components.Pages;

public partial class Today : IAsyncDisposable
{
    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    [Parameter, SupplyParameterFromQuery(Name = "filter")]
    public string? Filter { get; set; }

    [Parameter, SupplyParameterFromQuery(Name = "reminderId")]
    public Guid? ReminderId { get; set; }

    private readonly CancellationTokenSource lifetimeCts = new();
    private IReadOnlyList<ReminderSummary>? reminders;
    private IReadOnlyDictionary<string, string> customerNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private bool isLoading;
    private Guid? isCompleting;
    private Guid? pendingCompletionId;
    private Guid? pendingReopenId;
    private ReminderSummary? editingReminder;
    private string editTitle = string.Empty;
    private string editNote = string.Empty;
    private DateTime editDate;
    private TimeOnly editTime;
    private bool isSavingEdit;
    private bool confirmPastDueSave;
    private string? errorMessage;
    private string? editErrorMessage;
    private IJSObjectReference? module;
    private Guid? highlightedReminderId;

    private DateTimeOffset CurrentLocalTime => DateTimeOffset.Now;
    private string SelectedFilter => NormalizeFilter(Filter);

    // Summary values describe the full persisted workload. Filters and search
    // affect only the list below, never the workload counters above it.
    private IReadOnlyList<ReminderSummary> ActiveReminders => reminders?
        .Where(item => item.Status == ReminderStatus.Active)
        .ToArray() ?? [];

    private IReadOnlyList<ReminderSummary> VisibleReminders => reminders?
        .Where(MatchesSearch)
        .Where(MatchesSelectedFilter)
        .ToArray() ?? [];

    private IReadOnlyList<ReminderSummary> ActiveMatching => VisibleReminders
        .Where(item => item.Status == ReminderStatus.Active)
        .ToArray();

    private IReadOnlyList<ReminderSummary> CompletedMatching => VisibleReminders
        .Where(item => item.Status == ReminderStatus.Completed)
        .OrderByDescending(item => item.CompletedAtUtc)
        .ToArray();

    private IReadOnlyList<ReminderSummary> Overdue => ActiveMatching
        .Where(item => item.DueAtUtc <= CurrentLocalTime.ToUniversalTime())
        .OrderBy(item => item.DueAtUtc)
        .ToArray();

    private IReadOnlyList<ReminderSummary> DueToday => ActiveMatching
        .Where(item => item.DueAtUtc > CurrentLocalTime.ToUniversalTime() && item.DueAtUtc.ToLocalTime().Date == CurrentLocalTime.Date)
        .OrderBy(item => item.DueAtUtc)
        .ToArray();

    private IReadOnlyList<ReminderSummary> Upcoming => ActiveMatching
        .Where(item => item.DueAtUtc.ToLocalTime().Date > CurrentLocalTime.Date)
        .OrderBy(item => item.DueAtUtc)
        .ToArray();

    private int CompletedTodayCount => reminders?.Count(item =>
        item.Status == ReminderStatus.Completed &&
        item.CompletedAtUtc?.ToLocalTime().Date == CurrentLocalTime.Date) ?? 0;

    private int GlobalOverdueCount => ActiveReminders.Count(item => item.DueAtUtc <= CurrentLocalTime.ToUniversalTime());

    private int GlobalDueTodayCount => ActiveReminders.Count(item =>
        item.DueAtUtc > CurrentLocalTime.ToUniversalTime() &&
        item.DueAtUtc.ToLocalTime().Date == CurrentLocalTime.Date);

    private int GlobalUpcomingCount => ActiveReminders.Count(item =>
        item.DueAtUtc.ToLocalTime().Date > CurrentLocalTime.Date);

    private string CustomerName(ReminderSummary reminder) =>
        !string.IsNullOrWhiteSpace(reminder.CustomerId) && customerNames.TryGetValue(reminder.CustomerId, out var name)
            ? name
            : reminder.CustomerId ?? "Customer context unavailable";

    protected override Task OnInitializedAsync() => LoadAsync();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (reminders is null || ReminderId is not Guid reminderId || highlightedReminderId == reminderId || !reminders.Any(item => item.Id == reminderId))
        {
            return;
        }

        try
        {
            module ??= await Js.InvokeAsync<IJSObjectReference>("import", "./Components/Pages/Today.razor.js");
            await module.InvokeVoidAsync("scrollToReminder", $"today-reminder-{reminderId:D}");
            highlightedReminderId = reminderId;
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private async Task LoadAsync()
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        errorMessage = null;
        try
        {
            reminders = await CrabApiClient.GetRemindersAsync(lifetimeCts.Token);
            customerNames = await LoadCustomerNamesAsync(reminders, lifetimeCts.Token);
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            errorMessage = "Follow-ups could not be loaded. Check that the CRAB API and productivity store are available, then try again.";
        }
        finally
        {
            isLoading = false;
        }
    }

    private Task RequestCompleteAsync(ReminderSummary reminder)
    {
        pendingCompletionId = reminder.Id;
        pendingReopenId = null;
        return Task.CompletedTask;
    }

    private Task CancelCompleteAsync()
    {
        pendingCompletionId = null;
        return Task.CompletedTask;
    }

    private async Task ConfirmCompleteAsync(ReminderSummary reminder)
    {
        if (isCompleting is not null || pendingCompletionId != reminder.Id)
        {
            return;
        }

        isCompleting = reminder.Id;
        errorMessage = null;
        try
        {
            var completed = await CrabApiClient.CompleteReminderAsync(reminder.Id, lifetimeCts.Token);
            if (completed is not null)
            {
                ReplaceReminder(completed);
            }
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            errorMessage = "The follow-up could not be marked done. Its active state has been kept; please try again.";
        }
        finally
        {
            isCompleting = null;
            pendingCompletionId = null;
        }
    }

    private Task RequestReopenAsync(ReminderSummary reminder)
    {
        pendingReopenId = reminder.Id;
        pendingCompletionId = null;
        return Task.CompletedTask;
    }

    private Task CancelReopenAsync()
    {
        pendingReopenId = null;
        return Task.CompletedTask;
    }

    private async Task ConfirmReopenAsync(ReminderSummary reminder)
    {
        if (isCompleting is not null || pendingReopenId != reminder.Id)
        {
            return;
        }

        isCompleting = reminder.Id;
        errorMessage = null;
        try
        {
            var reopened = await CrabApiClient.ReopenReminderAsync(reminder.Id, lifetimeCts.Token);
            if (reopened is not null)
            {
                ReplaceReminder(reopened);
            }
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            errorMessage = "The follow-up could not be reopened. Its completed state has been kept; please try again.";
        }
        finally
        {
            isCompleting = null;
            pendingReopenId = null;
        }
    }

    private void BeginEdit(ReminderSummary reminder)
    {
        if (reminder.Status != ReminderStatus.Active)
        {
            return;
        }

        editingReminder = reminder;
        editTitle = reminder.Title;
        editNote = reminder.Note ?? string.Empty;
        var localDueAt = reminder.DueAtUtc.ToLocalTime();
        editDate = localDueAt.Date;
        editTime = TimeOnly.FromDateTime(localDueAt.DateTime);
        editErrorMessage = null;
        confirmPastDueSave = false;
    }

    private void CancelEdit()
    {
        editingReminder = null;
        confirmPastDueSave = false;
    }

    private Task SaveEditAsync() => SaveEditAsync(allowPastDue: false);

    private async Task SaveEditAsync(bool allowPastDue)
    {
        if (editingReminder is null || isSavingEdit)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(editTitle))
        {
            editErrorMessage = "Add a short title for this follow-up.";
            return;
        }

        var localDueAt = editDate.Date.Add(editTime.ToTimeSpan());
        if (localDueAt < CurrentLocalTime.LocalDateTime && !allowPastDue)
        {
            confirmPastDueSave = true;
            editErrorMessage = "This time has already passed.";
            return;
        }

        isSavingEdit = true;
        editErrorMessage = null;
        confirmPastDueSave = false;
        try
        {
            var offset = TimeZoneInfo.Local.GetUtcOffset(localDueAt);
            var dueAtUtc = new DateTimeOffset(DateTime.SpecifyKind(localDueAt, DateTimeKind.Unspecified), offset).ToUniversalTime();
            var updated = await CrabApiClient.UpdateReminderAsync(
                editingReminder.Id,
                editTitle.Trim(),
                dueAtUtc,
                string.IsNullOrWhiteSpace(editNote) ? null : editNote.Trim(),
                lifetimeCts.Token);
            if (updated is not null)
            {
                ReplaceReminder(updated);
                editingReminder = null;
            }
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            editErrorMessage = "The follow-up could not be saved. Check the API and try again.";
        }
        finally
        {
            isSavingEdit = false;
        }
    }

    private void SetEditPreset(int daysFromToday, int hour)
    {
        var target = CurrentLocalTime.Date.AddDays(daysFromToday).AddHours(hour);
        editDate = target.Date;
        editTime = TimeOnly.FromDateTime(target);
        confirmPastDueSave = false;
    }

    private void SetNextBusinessDayPreset()
    {
        var targetDate = CurrentLocalTime.Date.AddDays(1);
        while (targetDate.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            targetDate = targetDate.AddDays(1);
        }

        editDate = targetDate;
        editTime = new TimeOnly(9, 0);
        confirmPastDueSave = false;
    }

    private void OpenInAssistantAsync(ReminderSummary reminder)
    {
        var reference = customerNames.TryGetValue(reminder.CustomerId ?? string.Empty, out var customerName)
            ? customerName
            : reminder.CustomerId ?? "this customer";
        var customerReference = string.IsNullOrWhiteSpace(reminder.CustomerId)
            ? reference
            : $"{reference} ({reminder.CustomerId})";
        var prompt = $"M\u1edf h\u1ed3 s\u01a1 kh\u00e1ch h\u00e0ng {customerReference}. T\u00f4i c\u1ea7n theo d\u00f5i: {reminder.Title}";
        Navigation.NavigateTo($"/assistant?prompt={Uri.EscapeDataString(prompt)}");
    }

    private void ReplaceReminder(ReminderSummary replacement)
    {
        if (reminders is null)
        {
            return;
        }

        reminders = reminders.Select(item => item.Id == replacement.Id ? replacement : item).ToArray();
    }

    private bool MatchesSearch(ReminderSummary reminder)
    {
        var query = SearchText.Trim();
        if (query.Length == 0)
        {
            return true;
        }

        var customerName = customerNames.TryGetValue(reminder.CustomerId ?? string.Empty, out var name) ? name : string.Empty;
        return string.Join(' ', customerName, reminder.CustomerId, reminder.Title, reminder.Note, reminder.OpportunityId, reminder.CampaignId)
            .Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private bool MatchesSelectedFilter(ReminderSummary reminder) => SelectedFilter switch
    {
        "overdue" => reminder.Status == ReminderStatus.Active && reminder.DueAtUtc <= CurrentLocalTime.ToUniversalTime(),
        "today" => reminder.Status == ReminderStatus.Active && reminder.DueAtUtc.ToLocalTime().Date == CurrentLocalTime.Date && reminder.DueAtUtc > CurrentLocalTime.ToUniversalTime(),
        "upcoming" => reminder.Status == ReminderStatus.Active && reminder.DueAtUtc.ToLocalTime().Date > CurrentLocalTime.Date,
        "completed" => reminder.Status == ReminderStatus.Completed,
        _ => true
    };

    private string SearchText { get; set; } = string.Empty;

    private static string NormalizeFilter(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "overdue" => "overdue",
        "today" => "today",
        "upcoming" => "upcoming",
        "completed" => "completed",
        _ => "all"
    };

    private async Task<IReadOnlyDictionary<string, string>> LoadCustomerNamesAsync(
        IReadOnlyList<ReminderSummary> allReminders,
        CancellationToken cancellationToken)
    {
        var customerIds = allReminders
            .Select(item => item.CustomerId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Cast<string>()
            .ToArray();
        var customers = await Task.WhenAll(customerIds.Select(async id =>
        {
            try
            {
                var customer = await CrabApiClient.GetCustomerAsync(id, cancellationToken);
                return (Id: id, Name: customer?.FullName);
            }
            catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
            {
                return (Id: id, Name: (string?)null);
            }
        }));

        return customers
            .Where(item => !string.IsNullOrWhiteSpace(item.Name))
            .ToDictionary(item => item.Id, item => item.Name!, StringComparer.OrdinalIgnoreCase);
    }

    public async ValueTask DisposeAsync()
    {
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
        if (module is not null)
        {
            try
            {
                await module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
        }
    }
}

public sealed record TodayFollowUp(ReminderSummary Reminder, string CustomerName);
