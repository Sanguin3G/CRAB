using Crab.Contracts.AI;

namespace Crab.Api.AI;

/// <summary>
/// Captures safe logical tool observations for one gated conversation turn.
/// It deliberately excludes tool inputs and returned CRM/knowledge payloads.
/// </summary>
public sealed class ToolEvidenceCollector
{
    private readonly List<ChatToolObservation> observations = [];

    public void Clear() => observations.Clear();

    public void Record(string toolName, bool succeeded, string? errorType = null)
    {
        var kind = toolName switch
        {
            "search_customer" or "get_customer" or "get_customer_interactions" or
            "get_customer_opportunities" or "get_customer_campaigns" => ChatToolKind.McpCrm,
            "search_knowledge" => ChatToolKind.Knowledge,
            _ => ChatToolKind.Presentation
        };

        observations.Add(new ChatToolObservation(toolName, kind, succeeded, errorType));
    }

    public IReadOnlyList<ChatToolObservation> Snapshot() => observations.ToArray();
}
