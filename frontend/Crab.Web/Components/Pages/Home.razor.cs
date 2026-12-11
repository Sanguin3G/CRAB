using Crab.Contracts.Customers;
using Crab.Contracts.Reminders;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Pages;

public partial class Home : IAsyncDisposable
{
    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    private readonly CancellationTokenSource lifetimeCts = new();
    private IReadOnlyList<ReminderSummary>? reminders;
    private IReadOnlyList<CustomerSummary>? maturingCustomers = [];
    private IReadOnlyDictionary<string, string> customerNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private bool isLoading;
    private string? errorMessage;

    private DateTimeOffset CurrentLocalTime => DateTimeOffset.Now;

    private int overdueCount => reminders?.Count(item => item.DueAtUtc <= CurrentLocalTime.ToUniversalTime()) ?? 0;

    private int dueTodayCount => reminders?.Count(item =>
        item.DueAtUtc > CurrentLocalTime.ToUniversalTime() && item.DueAtUtc.ToLocalTime().Date == CurrentLocalTime.Date) ?? 0;

    private int upcomingCount => reminders?.Count(item => item.DueAtUtc.ToLocalTime().Date > CurrentLocalTime.Date) ?? 0;

    private IReadOnlyList<HomeFollowUp> focusItems => reminders?
        .OrderByDescending(item => item.DueAtUtc <= CurrentLocalTime.ToUniversalTime())
        .ThenBy(item => item.DueAtUtc)
        .Take(5)
        .Select(item => new HomeFollowUp(
            item,
            customerNames.TryGetValue(item.CustomerId ?? string.Empty, out var name)
                ? name
                : item.CustomerId ?? "Customer context unavailable"))
        .ToArray() ?? [];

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
            var maturing = LoadMaturingCustomersAsync(lifetimeCts.Token);
            reminders = await CrabApiClient.GetActiveRemindersAsync(lifetimeCts.Token);
            customerNames = await LoadCustomerNamesAsync(reminders, lifetimeCts.Token);
            maturingCustomers = await maturing;
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            errorMessage = "Your follow-up overview could not be loaded. Check that the CRAB API and productivity store are available, then try again.";
        }
        finally
        {
            isLoading = false;
        }
    }

    private void OpenInAssistantAsync(HomeFollowUp item)
    {
        var customerReference = string.IsNullOrWhiteSpace(item.Reminder.CustomerId)
            ? item.CustomerName
            : $"{item.CustomerName} ({item.Reminder.CustomerId})";
        var prompt = $"M\u1edf h\u1ed3 s\u01a1 kh\u00e1ch h\u00e0ng {customerReference}. T\u00f4i c\u1ea7n theo d\u00f5i: {item.Reminder.Title}";
        Navigation.NavigateTo($"/assistant?prompt={Uri.EscapeDataString(prompt)}");
    }

    private async Task<IReadOnlyList<CustomerSummary>?> LoadMaturingCustomersAsync(CancellationToken cancellationToken)
    {
        try
        {
            var customers = await CrabApiClient.SearchCustomersAsync(null, maturingWithinThirtyDays: true, limit: 25, cancellationToken);
            return customers
                .Where(customer => customer.NearestMaturityDate is not null)
                .OrderBy(customer => customer.NearestMaturityDate)
                .Take(5)
                .ToArray();
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            // Follow-ups are the primary content; a CRM hiccup should not hide them.
            return null;
        }
    }

    private string MaturityLabel(DateOnly? maturityDate)
    {
        if (maturityDate is not { } date)
        {
            return "No date";
        }

        var days = date.DayNumber - DateOnly.FromDateTime(CurrentLocalTime.Date).DayNumber;
        return days switch
        {
            <= 0 => "Today",
            1 => "Tomorrow",
            _ => $"In {days} days"
        };
    }

    private void PrepareRenewal(CustomerSummary customer)
    {
        var prompt = $"Prepare a maturity conversation for {customer.FullName} ({customer.Id}): what matures, open opportunities, and a suggested next step.";
        Navigation.NavigateTo($"/assistant?prompt={Uri.EscapeDataString(prompt)}");
    }

    private static string CustomerHref(string customerId) => $"/workspace?customerId={Uri.EscapeDataString(customerId)}";

    private string RelativeDue(ReminderSummary reminder)
    {
        var delta = reminder.DueAtUtc - CurrentLocalTime.ToUniversalTime();
        if (delta <= TimeSpan.Zero)
        {
            var overdue = -delta;
            return overdue.TotalHours >= 1 ? $"{(int)overdue.TotalHours}h overdue" : $"{Math.Max(1, overdue.Minutes)}m overdue";
        }

        return reminder.DueAtUtc.ToLocalTime().Date == CurrentLocalTime.Date
            ? $"Today - {reminder.DueAtUtc.ToLocalTime():HH:mm}"
            : reminder.DueAtUtc.ToLocalTime().Date == CurrentLocalTime.Date.AddDays(1)
                ? $"Tomorrow - {reminder.DueAtUtc.ToLocalTime():HH:mm}"
                : reminder.DueAtUtc.ToLocalTime().ToString("dd MMM - HH:mm");
    }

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

    private sealed record HomeFollowUp(ReminderSummary Reminder, string CustomerName);
}
