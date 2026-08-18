namespace Crab.MockCrm.Contracts;

public sealed record CampaignResponse(
    string CampaignId,
    string Name,
    string Objective,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate,
    string? ProductCode);
