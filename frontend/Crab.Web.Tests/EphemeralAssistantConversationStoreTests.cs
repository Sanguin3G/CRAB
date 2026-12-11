using Crab.Contracts.AI;
using Crab.Web.Preferences;
using Crab.Web.Services;

namespace Crab.Web.Tests;

public sealed class EphemeralAssistantConversationStoreTests
{
    [Fact]
    public void Snapshots_expire_after_the_idle_timeout_but_reads_keep_them_alive()
    {
        var clock = new ManualClock();
        var store = new EphemeralAssistantConversationStore(clock);
        var active = Snapshot();
        var idle = Snapshot();
        store.Save(active);
        store.Save(idle);

        clock.Advance(EphemeralAssistantConversationStore.IdleTimeout - TimeSpan.FromMinutes(5));
        Assert.True(store.TryGet(active.ConversationId!.Value, out _));

        clock.Advance(TimeSpan.FromMinutes(10));
        Assert.True(store.TryGet(active.ConversationId.Value, out var restored));
        Assert.Same(active, restored);
        Assert.False(store.TryGet(idle.ConversationId!.Value, out _));
    }

    private static AssistantWorkspaceSnapshot Snapshot() => new(
        Guid.NewGuid(),
        CrabModelProfile.Economy,
        ReasoningPreference.Automatic,
        null,
        null,
        [],
        new Dictionary<Guid, AssistantArtifactActionState>());

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan by) => now += by;
    }
}
