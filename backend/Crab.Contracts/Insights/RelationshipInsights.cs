namespace Crab.Contracts.Insights;

public sealed record RelationshipInsightsSummary(
    int CustomerCount,
    int OpportunityCount,
    int ActiveFollowUpCount,
    int OverdueFollowUpCount,
    int DueTodayFollowUpCount,
    int UpcomingFollowUpCount,
    int MaturingCustomerCount,
    IReadOnlyList<RelationshipBreakdown> OpportunitiesByStage,
    IReadOnlyList<RelationshipBreakdown> OpportunitiesByProduct,
    IReadOnlyList<RelationshipActivity> RecentActivity);

public sealed record RelationshipBreakdown(string Label, int Count);

public sealed record RelationshipActivity(
    string CustomerId,
    string CustomerName,
    string Channel,
    string Subject,
    DateTimeOffset OccurredAt);
