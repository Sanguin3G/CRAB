using Crab.Api.Auth;
using Crab.Integration.Auth;
using Crab.Integration.Crm;
using Crab.Contracts.Customers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/customers/{customerId}/interactions")]
public sealed class CustomerInteractionsController(ICrmClient crmClient, DemoToolAuthorizationPolicy authorizationPolicy) : ControllerBase
{
    /// <summary>Returns customer interactions through the configured CRM adapter.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CustomerInteraction>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<IReadOnlyList<CustomerInteraction>>> Get(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        if (!authorizationPolicy.CanInvoke(User, CrmToolNames.GetCustomerInteractions))
        {
            return Forbid();
        }

        var interactions = await crmClient.GetInteractionsAsync(customerId, cancellationToken);

        return interactions is null ? NotFound() : Ok(interactions);
    }
}
