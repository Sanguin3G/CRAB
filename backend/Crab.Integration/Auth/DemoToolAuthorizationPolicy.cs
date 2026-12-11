using System.Security.Claims;

namespace Crab.Integration.Auth;

public sealed class DemoToolAuthorizationPolicy
{
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> RoleTools =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [DemoRoles.RelationshipManager] = CrmToolNames.All,
            [DemoRoles.BranchManager] = CrmToolNames.All,
            [DemoRoles.Intern] = new HashSet<string>([CrmToolNames.SearchCustomer, CrmToolNames.GetCustomer], StringComparer.Ordinal)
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
