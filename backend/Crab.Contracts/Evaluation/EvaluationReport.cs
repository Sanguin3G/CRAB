using Crab.Contracts.AI;

namespace Crab.Contracts.Evaluation;

/// <summary>A completed, versioned evaluation snapshot produced by the explicit CRAB evaluator.</summary>
public sealed record EvaluationReport(
    string EvaluationSetVersion,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    string Provider,
    string Model,
    EvaluationSummary Summary,
    IReadOnlyList<EvaluationCaseResult> Cases,
    DraftingProductivitySummary? DraftingProductivity = null);

/// <summary>Computed evaluation metrics. Values are observations, not production SLAs.</summary>
public sealed record EvaluationSummary(
    EvaluationMetric Accuracy,
    EvaluationMetric ContextContinuity,
    EvaluationMetric VietnameseRobustness,
    EvaluationLatencySummary Latency);

/// <summary>A pass/total metric with an optional challenge target and interpretation note.</summary>
public sealed record EvaluationMetric(
    string Label,
    int Passed,
    int Total,
    string Target,
    string? Note = null)
{
    public decimal Percentage => Total == 0 ? 0 : decimal.Round(Passed * 100m / Total, 1);
}

/// <summary>Observed end-to-end response latency split by evaluation complexity.</summary>
public sealed record EvaluationLatencySummary(
    EvaluationLatencyMetric Simple,
    EvaluationLatencyMetric Complex);

/// <summary>Latency observations in milliseconds. P95 is descriptive for the available sample size.</summary>
public sealed record EvaluationLatencyMetric(
    int SampleCount,
    long? MedianMilliseconds,
    long? P95Milliseconds,
    string Target);

/// <summary>The result of one reviewable evaluation scenario.</summary>
public sealed record EvaluationCaseResult(
    string Id,
    string Title,
    string Category,
    IReadOnlyList<string> Tags,
    bool DemoCritical,
    bool Scored,
    bool Passed,
    long DurationMilliseconds,
    string LatencyClass,
    IReadOnlyList<string> Turns,
    IReadOnlyList<EvaluationCheckResult> Checks,
    IReadOnlyList<string> FailureCategories,
    ChatEvidence? Evidence,
    ChatEvidence? FinalTurnEvidence = null,
    string? SafeNote = null);

/// <summary>An expected-versus-observed assertion made by the evaluator without hidden reasoning.</summary>
public sealed record EvaluationCheckResult(
    string Name,
    bool Passed,
    string Expected,
    string Observed,
    string? FailureCategory = null);

/// <summary>A disclosed internal drafting-time measurement; it is not a real-RM validation claim.</summary>
public sealed record DraftingMeasurement(
    string Scenario,
    string ArtifactType,
    int ManualSeconds,
    int CrabGenerateSeconds,
    int CrabEditSeconds,
    string ParticipantType,
    string? Note = null,
    string? ScenarioId = null,
    string? MeasurementType = null,
    DateTimeOffset? MeasuredAtUtc = null)
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Scenario)
        && !string.IsNullOrWhiteSpace(ArtifactType)
        && !string.IsNullOrWhiteSpace(ParticipantType)
        && ManualSeconds > 0
        && CrabGenerateSeconds >= 0
        && CrabEditSeconds >= 0;

    public int CrabTotalSeconds => CrabGenerateSeconds + CrabEditSeconds;

    public decimal ReductionPercentage => !IsValid
        ? 0
        : decimal.Round((ManualSeconds - CrabTotalSeconds) * 100m / ManualSeconds, 1);
}

/// <summary>Aggregate of actual internal drafting measurements, kept distinct from RM pilot validation.</summary>
public sealed record DraftingProductivitySummary(
    IReadOnlyList<DraftingMeasurement> Measurements,
    decimal ReductionPercentage,
    string ValidationStatus,
    string Note,
    string MeasurementSetVersion = "CRAB-DRAFT-v1",
    int ManualSeconds = 0,
    int CrabTotalSeconds = 0,
    int ParticipantCount = 0,
    string? ParticipantRole = null)
{
    public bool MeetsChallengeTarget => ReductionPercentage >= 50m;
}

/// <summary>Reviewable input file for a disclosed drafting-time measurement set.</summary>
public sealed record DraftingMeasurementSet(
    string MeasurementSetVersion,
    string ParticipantLabel,
    string MeasurementType,
    IReadOnlyList<DraftingMeasurementScenario> Scenarios,
    IReadOnlyList<DraftingMeasurement> Measurements,
    string? Notes = null,
    int ParticipantCount = 0,
    string? ParticipantRole = null);

/// <summary>A reproducible scenario definition for a drafting-time measurement.</summary>
public sealed record DraftingMeasurementScenario(
    string ScenarioId,
    string Title,
    string ArtifactType,
    string Context);
