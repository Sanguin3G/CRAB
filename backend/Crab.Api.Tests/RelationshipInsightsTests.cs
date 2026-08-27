using Crab.Api.Insights;
using Crab.Api.Integrations.Crm;
using Crab.Api.Reminders;
using Crab.Contracts.Campaigns;
using Crab.Contracts.Customers;
using Crab.Contracts.Reminders;

namespace Crab.Api.Tests;

public sealed class RelationshipInsightsTests
{
    [Fact]
    public async Task Summary_aggregates_current_crm_facts_and_active_followups()
    {
        var now = new DateTimeOffset(2026, 8, 27, 12, 0, 0, TimeSpan.Zero);
        var today = DateOnly.FromDateTime(now.ToLocalTime().Date);
        var firstCustomer = new CustomerSummary(
            "CUS-001",
            "Nguyễn Văn An",
            "Priority",
            "a***@example.test",
            "09******12",
            today.AddDays(10));
        var secondCustomer = new CustomerSummary(
            "CUS-002",
            "Trần Minh Hà",
            "Mass",
            "h***@example.test",
            "09******34",
            null);
        var crm = new RecordingCrmClient
        {
            Customers = [firstCustomer, secondCustomer],
            Opportunities = new Dictionary<string, IReadOnlyList<CustomerOpportunity>>(StringComparer.OrdinalIgnoreCase)
            {
                ["CUS-001"] =
                [
                    new("OPP-001", "Protection review", "Insurance", "Discovery", null, "VND", null, "Collect priorities."),
                    new("OPP-002", "Deposit renewal", "TermDeposit", "Qualified", null, "VND", null, "Compare terms.")
                ],
                ["CUS-002"] =
                [
                    new("OPP-003", "Savings plan", "Savings", "Proposal", null, "VND", null, "Discuss horizon.")
                ]
            },
            Interactions = new Dictionary<string, IReadOnlyList<CustomerInteraction>>(StringComparer.OrdinalIgnoreCase)
            {
                ["CUS-001"] = [new("INT-001", now.AddDays(-1), "Call", "Protection review", "Discussed needs.", "Follow-up")],
                ["CUS-002"] = [new("INT-002", now.AddHours(-2), "Email", "Renewal note", "Shared options.", "Pending")]
            }
        };
        var reminders = new RecordingReminderService
        {
            Reminders =
            [
                Reminder("CUS-001", now.AddHours(-1), ReminderStatus.Active),
                Reminder("CUS-002", now.AddHours(2), ReminderStatus.Active),
                Reminder("CUS-001", now.AddDays(2), ReminderStatus.Active),
                Reminder("CUS-002", now.AddDays(-2), ReminderStatus.Completed)
            ]
        };

        var summary = await new RelationshipInsightsService(
            crm,
            reminders,
            new FixedTimeProvider(now)).GetAsync();

        Assert.Equal(2, summary.CustomerCount);
        Assert.Equal(3, summary.OpportunityCount);
        Assert.Equal(3, summary.ActiveFollowUpCount);
        Assert.Equal(1, summary.OverdueFollowUpCount);
        Assert.Equal(1, summary.DueTodayFollowUpCount);
        Assert.Equal(1, summary.UpcomingFollowUpCount);
        Assert.Equal(1, summary.MaturingCustomerCount);
        Assert.Equal(1, summary.OpportunitiesByStage.Single(item => item.Label == "Discovery").Count);
        Assert.Equal(1, summary.OpportunitiesByProduct.Single(item => item.Label == "Insurance").Count);
        Assert.Equal("Renewal note", summary.RecentActivity[0].Subject);
    }

    private static ReminderSummary Reminder(string customerId, DateTimeOffset dueAtUtc, ReminderStatus status) =>
        new(
            Guid.NewGuid(),
            "rm-demo-01",
            customerId,
            null,
            null,
            "Follow-up",
            null,
            dueAtUtc,
            status,
            dueAtUtc.AddDays(-1),
            status == ReminderStatus.Completed ? dueAtUtc : null);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class RecordingReminderService : IReminderService
    {
        public IReadOnlyList<ReminderSummary> Reminders { get; init; } = [];

        public Task<ReminderSummary> CreateAsync(ReminderCreateCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<ReminderSummary>> ListActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReminderSummary>>(Reminders.Where(item => item.Status == ReminderStatus.Active).ToArray());

        public Task<IReadOnlyList<ReminderSummary>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Reminders);

        public Task<ReminderSummary?> CompleteAsync(Guid reminderId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ReminderSummary?> ReopenAsync(Guid reminderId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ReminderSummary?> UpdateAsync(Guid reminderId, ReminderUpdateCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class RecordingCrmClient : ICrmClient
    {
        public IReadOnlyList<CustomerSummary> Customers { get; init; } = [];
        public IReadOnlyDictionary<string, IReadOnlyList<CustomerOpportunity>> Opportunities { get; init; } = new Dictionary<string, IReadOnlyList<CustomerOpportunity>>();
        public IReadOnlyDictionary<string, IReadOnlyList<CustomerInteraction>> Interactions { get; init; } = new Dictionary<string, IReadOnlyList<CustomerInteraction>>();

        public Task<bool> CheckAvailabilityAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task<IReadOnlyList<CustomerSummary>> SearchCustomersAsync(string? query, int? maturingWithinDays, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult(Customers.Take(limit).ToArray() as IReadOnlyList<CustomerSummary>);

        public Task<CustomerDetails?> GetCustomerAsync(string customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<CustomerDetails?>(null);

        public Task<IReadOnlyList<CustomerInteraction>?> GetInteractionsAsync(string customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomerInteraction>?>(Interactions.TryGetValue(customerId, out var value) ? value : []);

        public Task<IReadOnlyList<CustomerOpportunity>?> GetOpportunitiesAsync(string customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomerOpportunity>?>(Opportunities.TryGetValue(customerId, out var value) ? value : []);

        public Task<IReadOnlyList<CampaignSummary>> GetCampaignsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CampaignSummary>>([]);

        public Task<CampaignSummary?> GetCampaignAsync(string campaignId, CancellationToken cancellationToken = default) =>
            Task.FromResult<CampaignSummary?>(null);

        public Task<IReadOnlyList<CampaignSummary>?> GetCustomerCampaignsAsync(string customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CampaignSummary>?>([]);
    }
}
