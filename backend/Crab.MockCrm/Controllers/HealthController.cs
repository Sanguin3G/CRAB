using Crab.MockCrm.Services;
using Microsoft.AspNetCore.Mvc;

namespace Crab.MockCrm.Controllers;

[ApiController]
[Route("health")]
public sealed class HealthController(IMockCrmHealthService healthService) : ControllerBase
{
    /// <summary>Confirms that the mock CRM process and its SQLite database are available.</summary>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken = default)
    {
        var canConnect = await healthService.CanConnectAsync(cancellationToken);

        return canConnect
            ? Ok(new { status = "Healthy", database = "Available" })
            : StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Mock CRM database unavailable",
                Detail = "The mock CRM database could not be reached."
            });
    }
}
