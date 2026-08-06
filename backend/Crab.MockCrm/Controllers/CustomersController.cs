using Crab.MockCrm.Contracts;
using Crab.MockCrm.Services;
using Microsoft.AspNetCore.Mvc;

namespace Crab.MockCrm.Controllers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController(ICustomerService customerService) : ControllerBase
{
    /// <summary>Searches synthetic customers by ID, name, and upcoming maturity date.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CustomerListItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<CustomerListItemResponse>>> Search(
        [FromQuery] string? query,
        [FromQuery] int? maturingWithinDays,
        [FromQuery] int limit = 25,
        CancellationToken cancellationToken = default)
    {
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

        var results = await customerService.SearchAsync(
            query,
            maturingWithinDays,
            limit,
            cancellationToken);

        return Ok(results);
    }

    /// <summary>Returns one synthetic customer and all of their product holdings.</summary>
    [HttpGet("{customerId}")]
    [ProducesResponseType<CustomerDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDetailsResponse>> GetById(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerService.GetByIdAsync(customerId, cancellationToken);

        return customer is null ? NotFound() : Ok(customer);
    }
}
