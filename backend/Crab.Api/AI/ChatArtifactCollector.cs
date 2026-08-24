using Crab.Contracts.AI;

namespace Crab.Api.AI;

/// <summary>Captures typed, presentation-only artifacts for one gated agent turn.</summary>
public sealed class ChatArtifactCollector
{
    private readonly List<ChatArtifact> artifacts = [];

    public void Clear() => artifacts.Clear();

    public void Record(ChatArtifact artifact) => artifacts.Add(artifact);

    public IReadOnlyList<ChatArtifact> Snapshot() => artifacts.ToArray();
}
