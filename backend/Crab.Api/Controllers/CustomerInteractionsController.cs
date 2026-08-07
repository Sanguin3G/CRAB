using Crab.Api.Integrations.Crm;
using Crab.Contracts.Customers;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/customers/{customerId}/interactions")]
public sealed class CustomerInteractionsController(ICrmClient crmClient) : ControllerBase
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
        var interactions = await crmClient.GetInteractionsAsync(customerId, cancellationToken);

        return interactions is null ? NotFound() : Ok(interactions);
    }
}
