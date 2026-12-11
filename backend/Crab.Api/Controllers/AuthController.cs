using Crab.Api.Auth;
using Crab.Integration.Auth;
using Crab.Contracts.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(DemoAuthService authService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<DemoLoginResponse>(StatusCodes.Status200OK)]
    public ActionResult<DemoLoginResponse> Login([FromBody] DemoLoginRequest? request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Unauthorized(new { message = "Invalid demo credentials." });
        }

        var response = authService.Authenticate(request.Username, request.Password);
        return response is null
            ? Unauthorized(new { message = "Invalid demo credentials." })
            : Ok(response);
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<AuthenticatedUser> Me() => Ok(new AuthenticatedUser(
        User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty,
        User.FindFirst("crab_username")?.Value ?? string.Empty,
        User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ?? string.Empty,
        User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty));
}
