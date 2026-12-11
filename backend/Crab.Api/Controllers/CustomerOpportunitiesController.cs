using Crab.Api.Auth;
using Crab.Integration.Auth;
using Crab.Integration.Crm;
using Crab.Contracts.Customers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/customers/{customerId}/opportunities")]
public sealed class CustomerOpportunitiesController(ICrmClient crmClient, DemoToolAuthorizationPolicy authorizationPolicy) : ControllerBase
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
        if (!authorizationPolicy.CanInvoke(User, CrmToolNames.GetCustomerOpportunities))
        {
            return Forbid();
        }

        var opportunities = await crmClient.GetOpportunitiesAsync(customerId, cancellationToken);

        return opportunities is null ? NotFound() : Ok(opportunities);
    }
}
