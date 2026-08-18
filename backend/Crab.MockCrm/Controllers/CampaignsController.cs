using Crab.MockCrm.Contracts;
using Crab.MockCrm.Services;
using Microsoft.AspNetCore.Mvc;

namespace Crab.MockCrm.Controllers;

[ApiController]
[Route("api/campaigns")]
public sealed class CampaignsController(ICampaignService campaignService) : ControllerBase
{
    /// <summary>Returns all deterministic synthetic campaigns.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CampaignResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CampaignResponse>>> GetAll(
        CancellationToken cancellationToken = default)
    {
        return Ok(await campaignService.GetAllAsync(cancellationToken));
    }

    /// <summary>Returns one synthetic campaign.</summary>
    [HttpGet("{campaignId}")]
    [ProducesResponseType<CampaignResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CampaignResponse>> GetById(
        string campaignId,
        CancellationToken cancellationToken = default)
    {
        var campaign = await campaignService.GetByIdAsync(campaignId, cancellationToken);

        return campaign is null ? NotFound() : Ok(campaign);
    }
}
