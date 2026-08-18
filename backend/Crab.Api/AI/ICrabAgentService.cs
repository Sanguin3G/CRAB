using Crab.Contracts.AI;

namespace Crab.Api.AI;

public interface ICrabAgentService
{
    Task<ChatResponse> SendAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default);
}
