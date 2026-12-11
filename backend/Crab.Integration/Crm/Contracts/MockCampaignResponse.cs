namespace Crab.Integration.Crm.Contracts;

public sealed record MockCampaignResponse(
    string CampaignId,
    string Name,
    string Objective,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate,
    string? ProductCode);
