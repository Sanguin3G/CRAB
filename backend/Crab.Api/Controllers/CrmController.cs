using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Integration.Crm;
using Crab.Contracts.Crm;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Crab.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/crm")]
public sealed class CrmController(
    ICrmClient crmClient,
    IOptions<CrmApiOptions> options) : ControllerBase
{
    /// <summary>Returns safe status information for the configured CRM provider.</summary>
    [HttpGet("status")]
    [ProducesResponseType<CrmProviderStatus>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CrmProviderStatus>> GetStatus(
        CancellationToken cancellationToken = default)
    {
        var available = await crmClient.CheckAvailabilityAsync(cancellationToken);
        var configuration = options.Value;

        return Ok(new CrmProviderStatus(
            configuration.Provider,
            "Local CRM Simulation",
            UsesSyntheticData: true,
            available));
    }
}
