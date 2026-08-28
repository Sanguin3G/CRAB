using System.Net.Http.Headers;
using Crab.Web.Preferences;

namespace Crab.Web.ApiClients;

public sealed class CrabApiAuthHandler(DemoAuthSession authSession) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await authSession.EnsureLoadedAsync();
        if (!string.IsNullOrWhiteSpace(authSession.Token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authSession.Token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
