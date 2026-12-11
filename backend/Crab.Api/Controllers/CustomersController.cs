using Crab.Api.Auth;
using Crab.Integration.Auth;
using Crab.Integration.Crm;
using Crab.Contracts.Customers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/customers")]
public sealed class CustomersController(ICrmClient crmClient, DemoToolAuthorizationPolicy authorizationPolicy) : ControllerBase
{
    /// <summary>Searches customers through the configured CRM adapter.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CustomerSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<IReadOnlyList<CustomerSummary>>> Search(
        [FromQuery] string? query,
        [FromQuery] int? maturingWithinDays,
        [FromQuery] int limit = 25,
        CancellationToken cancellationToken = default)
    {
        if (!authorizationPolicy.CanInvoke(User, CrmToolNames.SearchCustomer))
        {
            return Forbid();
        }

        if (maturingWithinDays is < 0 or > 365)
        {
            ModelState.AddModelError(
                nameof(maturingWithinDays),
                "maturingWithinDays must be between 0 and 365.");
        }

        if (limit is < 1 or > 100)
        {
            ModelState.AddModelError(nameof(limit), "limit must be between 1 and 100.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var customers = await crmClient.SearchCustomersAsync(
            query,
            maturingWithinDays,
            limit,
            cancellationToken);

        return Ok(customers);
    }

    /// <summary>Returns one customer through the configured CRM adapter.</summary>
    [HttpGet("{customerId}")]
    [ProducesResponseType<CustomerDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<CustomerDetails>> GetById(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        if (!authorizationPolicy.CanInvoke(User, CrmToolNames.GetCustomer))
        {
            return Forbid();
        }

        var customer = await crmClient.GetCustomerAsync(customerId, cancellationToken);

        return customer is null ? NotFound() : Ok(customer);
    }
}
