namespace Crab.Evaluation;

public sealed record EvaluationSetDefinition(
    string Version,
    IReadOnlyList<EvaluationCaseDefinition> Cases);

public sealed record EvaluationCaseDefinition(
    string Id,
    string Title,
    string Category,
    IReadOnlyList<string> Tags,
    bool DemoCritical,
    bool Scored,
    string LatencyClass,
    IReadOnlyList<EvaluationTurnDefinition> Turns,
    EvaluationExpectation Expected);

public sealed record EvaluationTurnDefinition(
    string Message,
    bool StartNewConversation = false);

public sealed record EvaluationExpectation(
    string? CustomerId = null,
    string? OpportunityId = null,
    string? CampaignId = null,
    bool? OpportunityMustBeUnset = null,
    bool? CampaignMustBeUnset = null,
    IReadOnlyList<string>? RequiredTools = null,
    IReadOnlyList<string>? RequiredKnowledgeCategories = null,
    IReadOnlyList<string>? RequiredArtifacts = null,
    bool? KnowledgeMustBeEmpty = null,
    bool? ToolsMustBeEmpty = null,
    IReadOnlyList<string>? MessageMustContainAny = null,
    IReadOnlyList<string>? MessageMustNotContain = null);
