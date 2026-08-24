using Microsoft.Agents.AI;

namespace Crab.Api.AI;

/// <summary>Centralizes the session-scoped reference context used by CRM tools and UI projections.</summary>
public static class CrmConversationContextState
{
    public const string StateKey = "crab.crm.conversation-context";

    public static CrmConversationContext Get(AgentSession session) =>
        session.StateBag.GetValue<CrmConversationContext>(StateKey) ?? new CrmConversationContext();

    public static void Set(AgentSession session, CrmConversationContext context) =>
        session.StateBag.SetValue(StateKey, context);

    public static CrmConversationContext Copy(AgentSession session)
    {
        var context = Get(session);
        return new CrmConversationContext
        {
            ActiveCustomerId = context.ActiveCustomerId,
            ActiveOpportunityId = context.ActiveOpportunityId,
            ActiveCampaignId = context.ActiveCampaignId
        };
    }
}
