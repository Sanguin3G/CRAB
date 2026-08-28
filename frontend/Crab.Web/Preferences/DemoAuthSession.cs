using Crab.Contracts.Auth;

namespace Crab.Web.Preferences;

public sealed class DemoAuthSession(DemoAuthSessionInterop interop) : IAsyncDisposable
{
    private Task? loadTask;
    public string? Token { get; private set; }
    public AuthenticatedUser? User { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token) && User is not null;

    public Task EnsureLoadedAsync() => loadTask ??= LoadAsync();

    public async Task SetAsync(DemoLoginResponse response)
    {
        await interop.SaveTokenAsync(response.Token);
        Token = response.Token;
        User = response.User;
    }

    public void SetUser(AuthenticatedUser user) => User = user;

    public async Task ClearAsync()
    {
        await interop.ClearTokenAsync();
        Token = null;
        User = null;
    }

    private async Task LoadAsync()
    {
        Token = await interop.LoadTokenAsync();
        // The API remains the authority for user details; a token alone is not enough to open the workspace.
        User = null;
    }

    public ValueTask DisposeAsync() => interop.DisposeAsync();
}
