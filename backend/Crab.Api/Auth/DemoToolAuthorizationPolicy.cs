using System.Security.Claims;

namespace Crab.Api.Auth;

public sealed class DemoToolAuthorizationPolicy
{
    private static readonly IReadOnlySet<string> AllCrmTools = new HashSet<string>(
        ["search_customer", "get_customer", "get_customer_interactions", "get_customer_opportunities", "get_customer_campaigns"],
        StringComparer.Ordinal);

    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> RoleTools =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [DemoRoles.RelationshipManager] = AllCrmTools,
            [DemoRoles.BranchManager] = AllCrmTools,
            [DemoRoles.Intern] = new HashSet<string>(["search_customer", "get_customer"], StringComparer.Ordinal)
        };

    public bool CanInvoke(string? role, string toolName) =>
        role is not null && RoleTools.TryGetValue(role, out var tools) && tools.Contains(toolName);

    public bool CanInvoke(ClaimsPrincipal user, string toolName) =>
        CanInvoke(user.FindFirstValue(ClaimTypes.Role), toolName);

    public IReadOnlySet<string> GetAllowedTools(string? role) =>
        role is not null && RoleTools.TryGetValue(role, out var tools)
            ? tools
            : new HashSet<string>(StringComparer.Ordinal);
}
