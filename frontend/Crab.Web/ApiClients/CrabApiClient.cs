using System.Net.Http.Json;
using Crab.Contracts;

namespace Crab.Web.ApiClients;

public sealed class CrabApiClient(HttpClient httpClient)
{
    public async Task<SystemInfoResponse> GetSystemInfoAsync(
        CancellationToken cancellationToken = default)
    {
        var response = await httpClient.GetFromJsonAsync<SystemInfoResponse>(
            "/api/system/info",
            cancellationToken);

        return response ?? throw new InvalidOperationException(
            "The CRAB API returned an empty system information response.");
    }
}
