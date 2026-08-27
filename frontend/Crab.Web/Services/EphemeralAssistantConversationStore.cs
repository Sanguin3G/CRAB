using System.Collections.Concurrent;

namespace Crab.Web.Services;

/// <summary>
/// Holds resumable Assistant presentation snapshots only in the Web process.
/// The browser stores the opaque key, never the conversation content.
/// </summary>
public sealed class EphemeralAssistantConversationStore
{
    private readonly ConcurrentDictionary<Guid, AssistantWorkspaceSnapshot> snapshots = new();

    public void Save(AssistantWorkspaceSnapshot snapshot)
    {
        if (snapshot.ConversationId is Guid conversationId && conversationId != Guid.Empty)
        {
            snapshots[conversationId] = snapshot;
        }
    }

    public bool TryGet(Guid conversationId, out AssistantWorkspaceSnapshot? snapshot) =>
        snapshots.TryGetValue(conversationId, out snapshot);

    public void Remove(Guid? conversationId)
    {
        if (conversationId is Guid id)
        {
            snapshots.TryRemove(id, out _);
        }
    }
}
