namespace Crab.Api.AI;

public sealed class CrmConversationContext
{
    public string? ActiveCustomerId { get; set; }

    public string? ActiveOpportunityId { get; set; }

    public string? ActiveCampaignId { get; set; }
}
