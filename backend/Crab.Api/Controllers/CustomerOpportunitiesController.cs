using Crab.Api.Integrations.Crm;
using Crab.Contracts.Customers;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/customers/{customerId}/opportunities")]
public sealed class CustomerOpportunitiesController(ICrmClient crmClient) : ControllerBase
{
    /// <summary>Returns customer opportunities through the configured CRM adapter.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CustomerOpportunity>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<IReadOnlyList<CustomerOpportunity>>> Get(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var opportunities = await crmClient.GetOpportunitiesAsync(customerId, cancellationToken);

        return opportunities is null ? NotFound() : Ok(opportunities);
    }
}
