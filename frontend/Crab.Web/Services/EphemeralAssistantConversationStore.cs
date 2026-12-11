using System.Collections.Concurrent;

namespace Crab.Web.Services;

/// <summary>
/// Holds resumable Assistant presentation snapshots only in the Web process.
/// The browser stores the opaque key, never the conversation content.
/// Snapshots idle for longer than <see cref="IdleTimeout"/> are dropped, matching the API's
/// conversation lifetime, and the store never holds more than <see cref="MaxSnapshots"/>.
/// </summary>
public sealed class EphemeralAssistantConversationStore(TimeProvider? timeProvider = null)
{
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromHours(2);

    public const int MaxSnapshots = 500;

    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;
    private readonly ConcurrentDictionary<Guid, Entry> snapshots = new();

    public void Save(AssistantWorkspaceSnapshot snapshot)
    {
        if (snapshot.ConversationId is Guid conversationId && conversationId != Guid.Empty)
        {
            RemoveStale(conversationId);
            snapshots[conversationId] = new Entry(snapshot, clock.GetUtcNow());
        }
    }

    public bool TryGet(Guid conversationId, out AssistantWorkspaceSnapshot? snapshot)
    {
        snapshot = null;
        if (!snapshots.TryGetValue(conversationId, out var entry))
        {
            return false;
        }

        var now = clock.GetUtcNow();
        if (now - entry.LastAccess > IdleTimeout)
        {
            snapshots.TryRemove(new KeyValuePair<Guid, Entry>(conversationId, entry));
            return false;
        }

        snapshots.TryUpdate(conversationId, entry with { LastAccess = now }, entry);
        snapshot = entry.Snapshot;
        return true;
    }

    public void Remove(Guid? conversationId)
    {
        if (conversationId is Guid id)
        {
            snapshots.TryRemove(id, out _);
        }
    }

    private void RemoveStale(Guid saving)
    {
        var cutoff = clock.GetUtcNow() - IdleTimeout;
        var excess = snapshots.Count + (snapshots.ContainsKey(saving) ? 0 : 1) - MaxSnapshots;
        foreach (var pair in snapshots.OrderBy(pair => pair.Value.LastAccess))
        {
            if (pair.Value.LastAccess >= cutoff && excess <= 0)
            {
                break;
            }

            if (pair.Key != saving && snapshots.TryRemove(pair))
            {
                excess--;
            }
        }
    }

    private sealed record Entry(AssistantWorkspaceSnapshot Snapshot, DateTimeOffset LastAccess);
}
