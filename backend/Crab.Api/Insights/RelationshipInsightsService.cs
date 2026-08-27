using Crab.Api.Integrations.Crm;
using Crab.Api.Reminders;
using Crab.Contracts.Insights;
using Crab.Contracts.Reminders;

namespace Crab.Api.Insights;

public sealed class RelationshipInsightsService(
    ICrmClient crmClient,
    IReminderService reminderService,
    TimeProvider timeProvider)
{
    public async Task<RelationshipInsightsSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        var customers = await crmClient.SearchCustomersAsync(null, null, 100, cancellationToken);
        // Mock CRM exposes customer-scoped collections, so the projection has
        // to fan out. Keep that fan-out bounded; the browser still makes one
        // request to this read-only summary endpoint.
        var customerDetails = new CustomerPortfolio[customers.Count];
        await Parallel.ForEachAsync(
            Enumerable.Range(0, customers.Count),
            new ParallelOptions
            {
                CancellationToken = cancellationToken,
                MaxDegreeOfParallelism = 8
            },
            async (index, token) =>
            {
                var customer = customers[index];
                var opportunities = await crmClient.GetOpportunitiesAsync(customer.Id, token) ?? [];
                var interactions = await crmClient.GetInteractionsAsync(customer.Id, token) ?? [];
                customerDetails[index] = new CustomerPortfolio(customer, opportunities, interactions);
            });
        var reminders = await reminderService.ListAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();
        var today = now.ToLocalTime().Date;
        var activeReminders = reminders.Where(item => item.Status == ReminderStatus.Active).ToArray();

        var opportunities = customerDetails.SelectMany(item => item.Opportunities).ToArray();
        var activities = customerDetails
            .SelectMany(item => item.Interactions.Select(interaction => new RelationshipActivity(
                item.Customer.Id,
                item.Customer.FullName,
                interaction.Channel,
                interaction.Subject,
                interaction.OccurredAt)))
            .OrderByDescending(item => item.OccurredAt)
            .Take(8)
            .ToArray();

        return new RelationshipInsightsSummary(
            customers.Count,
            opportunities.Length,
            activeReminders.Length,
            activeReminders.Count(item => item.DueAtUtc <= now),
            activeReminders.Count(item => item.DueAtUtc > now && item.DueAtUtc.ToLocalTime().Date == today),
            activeReminders.Count(item => item.DueAtUtc.ToLocalTime().Date > today),
            customers.Count(item => item.NearestMaturityDate is not null && item.NearestMaturityDate.Value <= DateOnly.FromDateTime(today.AddDays(30))),
            opportunities
                .GroupBy(item => item.Stage, StringComparer.OrdinalIgnoreCase)
                .Select(group => new RelationshipBreakdown(group.Key, group.Count()))
                .OrderByDescending(item => item.Count)
                .ThenBy(item => item.Label)
                .ToArray(),
            opportunities
                .GroupBy(item => item.ProductType, StringComparer.OrdinalIgnoreCase)
                .Select(group => new RelationshipBreakdown(group.Key, group.Count()))
                .OrderByDescending(item => item.Count)
                .ThenBy(item => item.Label)
                .ToArray(),
            activities);
    }

    private sealed record CustomerPortfolio(
        Crab.Contracts.Customers.CustomerSummary Customer,
        IReadOnlyList<Crab.Contracts.Customers.CustomerOpportunity> Opportunities,
        IReadOnlyList<Crab.Contracts.Customers.CustomerInteraction> Interactions);
}
