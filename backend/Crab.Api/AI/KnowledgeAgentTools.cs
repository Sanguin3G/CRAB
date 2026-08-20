using System.ComponentModel;
using System.Text.Json;
using Crab.Api.Knowledge;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Crab.Api.AI;

public sealed class KnowledgeAgentTools(
    IKnowledgeSearch knowledgeSearch,
    Guid conversationId,
    KnowledgeEvidenceCollector evidenceCollector,
    ILogger<KnowledgeAgentTools> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IList<AITool> CreateTools() =>
    [
        AIFunctionFactory.Create(
            SearchKnowledgeAsync,
            name: "search_knowledge",
            description: "Searches CRAB's approved banking product, policy, and RM guidance knowledge base. Use this for product features, eligibility rules, consultation guidance, policy/process information, and evidence needed for suitability explanations. Do not use this for current customer, opportunity, interaction, campaign, or holding facts; use CRM tools for those.")
    ];

    [Description("Search approved product, policy, and relationship-manager guidance knowledge. Use CRM tools for current customer and opportunity facts.")]
    public async Task<string> SearchKnowledgeAsync(
        string query,
        string? category = null,
        string? productCode = null,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Knowledge agent tool invoked. ConversationId={ConversationId}, QueryLength={QueryLength}, Category={Category}, ProductCode={ProductCode}",
            conversationId,
            query?.Length ?? 0,
            category,
            productCode);

        if (string.IsNullOrWhiteSpace(query))
        {
            return JsonSerializer.Serialize(
                new KnowledgeEvidenceResponse([], "No knowledge query was provided."),
                JsonOptions);
        }

        var results = await knowledgeSearch.SearchAsync(
            query,
            new KnowledgeSearchOptions(Category: category, ProductCode: productCode),
            cancellationToken);

        var evidence = results
            .Select(result => new KnowledgeEvidence(
                result.Content,
                result.SourceTitle,
                result.SourceReference,
                result.Heading,
                result.ProductCode,
                result.Category,
                result.ChunkIndex))
            .ToArray();

        evidenceCollector.Record(results);

        var message = evidence.Length == 0
            ? "No accepted knowledge evidence supports this question. Do not answer product or policy claims from memory."
            : null;

        return JsonSerializer.Serialize(new KnowledgeEvidenceResponse(evidence, message), JsonOptions);
    }

    private sealed record KnowledgeEvidenceResponse(
        IReadOnlyList<KnowledgeEvidence> Evidence,
        string? Message);

    private sealed record KnowledgeEvidence(
        string Content,
        string SourceTitle,
        string SourceReference,
        string? Heading,
        string? ProductCode,
        string? Category,
        int ChunkIndex);
}
