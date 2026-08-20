using Crab.Api.Knowledge;
using Crab.Contracts.AI;

namespace Crab.Api.AI;

/// <summary>
/// Collects source metadata for successful knowledge-tool calls in one agent run.
/// It intentionally excludes retrieved content and vector data.
/// </summary>
public sealed class KnowledgeEvidenceCollector
{
    private readonly List<ChatKnowledgeSource> sources = [];

    public void Clear() => sources.Clear();

    public void Record(IEnumerable<KnowledgeSearchResult> results)
    {
        foreach (var result in results)
        {
            var source = new ChatKnowledgeSource(
                result.SourceTitle,
                result.SourceReference,
                result.ProductCode,
                result.Category);

            if (!sources.Contains(source))
            {
                sources.Add(source);
            }
        }
    }

    public IReadOnlyList<ChatKnowledgeSource> Snapshot() => sources.ToArray();
}
