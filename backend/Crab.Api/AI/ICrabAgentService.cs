using Crab.Contracts.AI;

namespace Crab.Api.AI;

public interface ICrabAgentService
{
    Task<ChatResponse> SendAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default);

    Task<ChatResponse> SendAsync(ChatRequest request, string userId, string bearerToken, CancellationToken cancellationToken = default) =>
        SendAsync(request, cancellationToken);

    Task<CrmConversationContext?> GetConversationContextAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<bool> HasConversationAsync(Guid conversationId);

    Task<bool> HasConversationAsync(Guid conversationId, string userId) => HasConversationAsync(conversationId);

    Task<bool> DeleteConversationAsync(Guid conversationId, string userId) => Task.FromResult(false);
}
