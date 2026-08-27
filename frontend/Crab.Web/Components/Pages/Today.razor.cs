using Crab.Contracts.Reminders;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Pages;

public partial class Today : IAsyncDisposable
{
    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    private readonly CancellationTokenSource lifetimeCts = new();
    private IReadOnlyList<ReminderSummary>? reminders;
    private IReadOnlyDictionary<string, string> customerNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private bool isLoading;
    private Guid? isCompleting;
    private string? errorMessage;

    private DateTimeOffset CurrentLocalTime => DateTimeOffset.Now;

    private IReadOnlyList<TodayFollowUp> overdue => ProjectReminders(item => item.DueAtUtc <= CurrentLocalTime.ToUniversalTime());

    private IReadOnlyList<TodayFollowUp> dueToday => ProjectReminders(item =>
        item.DueAtUtc > CurrentLocalTime.ToUniversalTime() &&
        item.DueAtUtc.ToLocalTime().Date == CurrentLocalTime.Date);

    private IReadOnlyList<TodayFollowUp> upcoming => ProjectReminders(item => item.DueAtUtc.ToLocalTime().Date > CurrentLocalTime.Date);

    protected override Task OnInitializedAsync() => LoadAsync();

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
            reminders = await CrabApiClient.GetActiveRemindersAsync(lifetimeCts.Token);
            customerNames = await LoadCustomerNamesAsync(reminders, lifetimeCts.Token);
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            errorMessage = "Active follow-ups could not be loaded. Check that the CRAB API and productivity store are available, then try again.";
        }
        finally
        {
            isLoading = false;
        }
    }

    private async Task CompleteAsync(ReminderSummary reminder)
    {
        if (isCompleting is not null)
        {
            return;
        }

        isCompleting = reminder.Id;
        errorMessage = null;
        try
        {
            var completed = await CrabApiClient.CompleteReminderAsync(reminder.Id, lifetimeCts.Token);
            if (completed is not null && reminders is not null)
            {
                reminders = reminders.Where(item => item.Id != reminder.Id).ToArray();
            }
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            errorMessage = "The reminder could not be completed. Its active state has been kept; please try again.";
        }
        finally
        {
            isCompleting = null;
        }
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

    private IReadOnlyList<TodayFollowUp> ProjectReminders(Func<ReminderSummary, bool> predicate) =>
        reminders?
            .Where(predicate)
            .OrderBy(item => item.DueAtUtc)
            .Select(item => new TodayFollowUp(
                item,
                customerNames.TryGetValue(item.CustomerId ?? string.Empty, out var customerName)
                    ? customerName
                    : item.CustomerId ?? "Customer context unavailable"))
            .ToArray() ?? [];

    private async Task<IReadOnlyDictionary<string, string>> LoadCustomerNamesAsync(
        IReadOnlyList<ReminderSummary> activeReminders,
        CancellationToken cancellationToken)
    {
        var customerIds = activeReminders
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

    public ValueTask DisposeAsync()
    {
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
        return ValueTask.CompletedTask;
    }
}

public sealed record TodayFollowUp(ReminderSummary Reminder, string CustomerName);
