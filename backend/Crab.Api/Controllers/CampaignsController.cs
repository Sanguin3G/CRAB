using Crab.Api.Auth;
using Crab.Integration.Auth;
using Crab.Integration.Crm;
using Crab.Contracts.Campaigns;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/campaigns")]
public sealed class CampaignsController(ICrmClient crmClient, DemoToolAuthorizationPolicy authorizationPolicy) : ControllerBase
{
    /// <summary>Returns campaigns through the configured CRM adapter.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CampaignSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<IReadOnlyList<CampaignSummary>>> GetAll(
        CancellationToken cancellationToken = default)
    {
        if (!authorizationPolicy.CanInvoke(User, CrmToolNames.GetCustomerCampaigns))
        {
            return Forbid();
        }

        return Ok(await crmClient.GetCampaignsAsync(cancellationToken));
    }

    /// <summary>Returns one campaign through the configured CRM adapter.</summary>
    [HttpGet("{campaignId}")]
    [ProducesResponseType<CampaignSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<CampaignSummary>> GetById(
        string campaignId,
        CancellationToken cancellationToken = default)
    {
        if (!authorizationPolicy.CanInvoke(User, CrmToolNames.GetCustomerCampaigns))
        {
            return Forbid();
        }

        var campaign = await crmClient.GetCampaignAsync(campaignId, cancellationToken);

        return campaign is null ? NotFound() : Ok(campaign);
    }
}
