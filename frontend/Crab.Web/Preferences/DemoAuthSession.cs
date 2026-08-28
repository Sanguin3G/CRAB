using Crab.Contracts.Auth;

namespace Crab.Web.Preferences;

public sealed class DemoAuthSession(DemoAuthSessionInterop interop) : IAsyncDisposable
{
    private readonly object sync = new();
    private Task? loadTask;
    private long stateVersion;
    public string? Token { get; private set; }
    public AuthenticatedUser? User { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token) && User is not null;

    public Task EnsureLoadedAsync()
    {
        lock (sync)
        {
            return loadTask ??= LoadAsync(stateVersion);
        }
    }

    public async Task SetAsync(DemoLoginResponse response)
    {
        await interop.SaveTokenAsync(response.Token);
        lock (sync)
        {
            stateVersion++;
            Token = response.Token;
            User = response.User;
            loadTask = Task.CompletedTask;
        }
    }

    public void SetUser(AuthenticatedUser user)
    {
        lock (sync)
        {
            User = user;
        }
    }

    public async Task ClearAsync()
    {
        await interop.ClearTokenAsync();
        lock (sync)
        {
            stateVersion++;
            Token = null;
            User = null;
            loadTask = Task.CompletedTask;
        }
    }

    private async Task LoadAsync(long expectedVersion)
    {
        try
        {
            var token = await interop.LoadTokenAsync();
            lock (sync)
            {
                if (expectedVersion != stateVersion)
                {
                    return;
                }

                Token = token;
                // The API remains the authority for user details; a token alone is not enough to open the workspace.
                User = null;
            }
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains(
            "JavaScript interop calls cannot be issued at this time",
            StringComparison.Ordinal))
        {
            // A prerendered component may ask the API client to hydrate before
            // the browser circuit is interactive. Leave the task retryable;
            // MainLayout performs the normal hydration after first render.
            lock (sync)
            {
                if (expectedVersion == stateVersion)
                {
                    loadTask = null;
                }
            }
        }
    }

    public ValueTask DisposeAsync() => interop.DisposeAsync();
}
