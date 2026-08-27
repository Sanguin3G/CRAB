using Crab.Contracts.AI;

namespace Crab.Api.AI;

public interface ICrabAgentService
{
    Task<ChatResponse> SendAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default);

    Task<CrmConversationContext?> GetConversationContextAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<bool> HasConversationAsync(Guid conversationId);
}
