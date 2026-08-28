namespace Crab.Contracts.Auth;

public sealed record DemoLoginRequest(string Username, string Password);

public sealed record AuthenticatedUser(string UserId, string Username, string DisplayName, string Role);

public sealed record DemoLoginResponse(string Token, AuthenticatedUser User, DateTimeOffset ExpiresAtUtc);
