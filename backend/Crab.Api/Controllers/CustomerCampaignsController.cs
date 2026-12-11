using Crab.Api.Auth;
using Crab.Integration.Auth;
using Crab.Integration.Crm;
using Crab.Contracts.Campaigns;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/customers/{customerId}/campaigns")]
public sealed class CustomerCampaignsController(ICrmClient crmClient, DemoToolAuthorizationPolicy authorizationPolicy) : ControllerBase
{
    /// <summary>Returns campaigns targeting a customer through the CRM adapter.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CampaignSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<IReadOnlyList<CampaignSummary>>> GetForCustomer(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        if (!authorizationPolicy.CanInvoke(User, CrmToolNames.GetCustomerCampaigns))
        {
            return Forbid();
        }

        var campaigns = await crmClient.GetCustomerCampaignsAsync(customerId, cancellationToken);

        return campaigns is null ? NotFound() : Ok(campaigns);
    }
}
