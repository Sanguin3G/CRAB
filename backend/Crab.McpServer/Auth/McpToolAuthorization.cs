using Crab.Integration.Auth;

namespace Crab.McpServer.Auth;

public sealed class McpToolAuthorization(
    IHttpContextAccessor httpContextAccessor,
    DemoToolAuthorizationPolicy policy)
{
    public void Demand(string toolName)
    {
        var principal = httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true ||
            !policy.CanInvoke(principal.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value, toolName))
        {
            throw new McpToolAuthorizationException("Your current demo role is not authorized to use this CRM capability.");
        }
    }
}

public sealed class McpToolAuthorizationException(string message) : Exception(message);
