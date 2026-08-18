using Crab.MockCrm.Contracts;
using Crab.MockCrm.Services;
using Microsoft.AspNetCore.Mvc;

namespace Crab.MockCrm.Controllers;

[ApiController]
[Route("api/customers/{customerId}/campaigns")]
public sealed class CustomerCampaignsController(ICampaignService campaignService) : ControllerBase
{
    /// <summary>Returns campaigns targeting one synthetic customer.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CampaignResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CampaignResponse>>> GetForCustomer(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var campaigns = await campaignService.GetForCustomerAsync(customerId, cancellationToken);

        return campaigns is null ? NotFound() : Ok(campaigns);
    }
}
