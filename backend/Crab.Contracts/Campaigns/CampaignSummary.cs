namespace Crab.Contracts.Campaigns;

public sealed record CampaignSummary(
    string Id,
    string Name,
    string Objective,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate,
    string? ProductCode);
