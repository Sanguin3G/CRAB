using Crab.Api.Auth;
using Crab.Integration.Auth;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Microsoft.Extensions.Options;

namespace Crab.Api.Tests;

public sealed class DemoAuthTests
{
    private static DemoAuthService CreateService() => new(
        Options.Create(new DemoAuthOptions
        {
            Issuer = "CRAB.Demo",
            Audience = "CRAB.Demo.Client",
            SigningKey = "testing-only-crab-demo-signing-key-please-do-not-use",
            Users = [new DemoUserDefinition { UserId = "rm-1", Username = "rm", DisplayName = "RM", Role = DemoRoles.RelationshipManager, PasswordHash = "100000$Y3JhYi1kYXkxMi1zYWx0$OU3PIoHJRDGsao7LVVpRZPwO93O7+hSVJtVAFAlromI=" }]
        }), TimeProvider.System);

    [Fact]
    public void Valid_credentials_return_server_owned_role()
    {
        var result = CreateService().Authenticate("rm", "crab-rm-2026");
        Assert.Equal(DemoRoles.RelationshipManager, result?.User.Role);
        Assert.Contains("eyJ", result?.Token);
    }

    [Fact]
    public void Invalid_credentials_are_rejected() => Assert.Null(CreateService().Authenticate("rm", "Branch Manager"));

    [Fact]
    public void Policy_defaults_to_deny_for_unknown_role_and_tool()
    {
        var policy = new DemoToolAuthorizationPolicy();
        Assert.False(policy.CanInvoke("Unknown", "search_customer"));
        Assert.False(policy.CanInvoke(DemoRoles.Intern, "get_customer_opportunities"));
        Assert.True(policy.CanInvoke(DemoRoles.Intern, "get_customer"));
    }
}
