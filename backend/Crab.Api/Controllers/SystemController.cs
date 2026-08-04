using System.Reflection;
using Crab.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/system")]
public sealed class SystemController(IHostEnvironment hostEnvironment) : ControllerBase
{
    /// <summary>Returns non-sensitive information about the running CRAB API.</summary>
    [HttpGet("info")]
    [ProducesResponseType<SystemInfoResponse>(StatusCodes.Status200OK)]
    public ActionResult<SystemInfoResponse> GetInfo(CancellationToken cancellationToken)
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString();

        return Ok(new SystemInfoResponse(
            "CRAB API",
            hostEnvironment.EnvironmentName,
            string.IsNullOrWhiteSpace(version) ? "0.0.0" : version,
            DateTimeOffset.UtcNow));
    }
}
