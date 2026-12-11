using Crab.Contracts.AI;

namespace Crab.Api.AI;

public interface ICrabAgentService
{
    Task<ChatResponse> SendAsync(ChatRequest request, string userId, string bearerToken, CancellationToken cancellationToken = default);

    Task<CrmConversationContext?> GetConversationContextAsync(Guid conversationId, CancellationToken cancellationToken = default);

    Task<bool> HasConversationAsync(Guid conversationId, string userId);

    Task<Guid> EnsureConversationAsync(string userId, string bearerToken, CancellationToken cancellationToken = default);

    Task<bool> DeleteConversationAsync(Guid conversationId, string userId);
}
