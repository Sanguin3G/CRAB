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
    DraftingProductivitySummary? DraftingProductivity = null,
    DraftingSyntheticBaseline? DraftingSyntheticBaseline = null);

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
    DateTimeOffset? MeasuredAtUtc = null,
    long? ManualMilliseconds = null,
    long? CrabGenerateMilliseconds = null,
    long? CrabEditMilliseconds = null,
    long? ManualActiveMilliseconds = null,
    long? CrabActiveMilliseconds = null,
    long? SyntheticTypingMilliseconds = null,
    decimal? ActiveEditingReductionPercentage = null,
    decimal? SyntheticReductionPercentage = null,
    bool Interrupted = false,
    bool ManualPasteDetected = false)
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Scenario)
        && !string.IsNullOrWhiteSpace(ArtifactType)
        && !string.IsNullOrWhiteSpace(ParticipantType)
        && EffectiveManualMilliseconds > 0
        && EffectiveCrabGenerateMilliseconds >= 0
        && EffectiveCrabEditMilliseconds >= 0;

    public int CrabTotalSeconds => CrabGenerateSeconds + CrabEditSeconds;

    public long EffectiveManualMilliseconds => ManualMilliseconds ?? ManualSeconds * 1000L;

    public long EffectiveCrabGenerateMilliseconds => CrabGenerateMilliseconds ?? CrabGenerateSeconds * 1000L;

    public long EffectiveCrabEditMilliseconds => CrabEditMilliseconds ?? CrabEditSeconds * 1000L;

    public long EffectiveCrabTotalMilliseconds => EffectiveCrabGenerateMilliseconds + EffectiveCrabEditMilliseconds;

    public decimal ReductionPercentage => !IsValid
        ? 0
        : DraftMeasurementCalculator.CalculateReductionPercentage(EffectiveManualMilliseconds, EffectiveCrabTotalMilliseconds);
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
    string? ParticipantRole = null,
    long? ManualMilliseconds = null,
    long? CrabTotalMilliseconds = null,
    decimal? ActiveEditingReductionPercentage = null,
    long? SyntheticTypingMilliseconds = null,
    decimal? SyntheticReductionPercentage = null,
    int StandardWordsPerMinute = DraftMeasurementCalculator.OfficialStandardWordsPerMinute,
    string? CaptureMethod = null)
{
    public bool MeetsChallengeTarget => ReductionPercentage >= 50m;
}

/// <summary>
/// A reproducible 60-WPM typing-duration reference calculated from CRAB-DRAFT canonical text.
/// It is a supporting engineering benchmark, never human productivity evidence or a reduction claim.
/// </summary>
public sealed record DraftingSyntheticBaseline(
    string MeasurementSetVersion,
    int StandardWordsPerMinute,
    IReadOnlyList<DraftingSyntheticBaselineScenario> Scenarios,
    long TotalMilliseconds,
    string Note)
{
    public int ScenarioCount => Scenarios.Count;
}

/// <summary>Safe synthetic typing metadata; canonical reference text is deliberately not disclosed.</summary>
public sealed record DraftingSyntheticBaselineScenario(
    string ScenarioId,
    string Title,
    string ArtifactType,
    int CharacterCount,
    long SyntheticTypingMilliseconds);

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

/// <summary>Validates and aggregates disclosed drafting measurements for the published evaluation snapshot.</summary>
public static class DraftingProductivityCalculator
{
    public static DraftingProductivitySummary Calculate(DraftingMeasurementSet measurementSet)
    {
        ArgumentNullException.ThrowIfNull(measurementSet);

        if (string.IsNullOrWhiteSpace(measurementSet.MeasurementSetVersion))
        {
            throw new ArgumentException("Measurement set version is required.", nameof(measurementSet));
        }

        if (measurementSet.Measurements.Count == 0)
        {
            throw new ArgumentException("At least one drafting measurement is required.", nameof(measurementSet));
        }

        if (string.IsNullOrWhiteSpace(measurementSet.ParticipantLabel) ||
            string.IsNullOrWhiteSpace(measurementSet.MeasurementType) ||
            string.IsNullOrWhiteSpace(measurementSet.ParticipantRole) ||
            measurementSet.ParticipantCount < 1)
        {
            throw new ArgumentException(
                "A completed drafting measurement set requires a participant label, role, measurement type, and positive participant count.",
                nameof(measurementSet));
        }

        var invalidScenarioIds = measurementSet.Measurements
            .Where(measurement => !measurement.IsValid)
            .Select(measurement => measurement.ScenarioId ?? measurement.Scenario)
            .ToArray();
        if (invalidScenarioIds.Length > 0)
        {
            throw new ArgumentException(
                $"Invalid drafting measurement(s): {string.Join(", ", invalidScenarioIds)}. Manual time must be positive and generation/edit time cannot be negative.",
                nameof(measurementSet));
        }

        ValidateScenarioCoverage(measurementSet);

        var manualMilliseconds = measurementSet.Measurements.Sum(measurement => measurement.EffectiveManualMilliseconds);
        var crabTotalMilliseconds = measurementSet.Measurements.Sum(measurement => measurement.EffectiveCrabTotalMilliseconds);
        var reduction = DraftMeasurementCalculator.CalculateReductionPercentage(manualMilliseconds, crabTotalMilliseconds);
        var manualActive = measurementSet.Measurements.Where(item => item.ManualActiveMilliseconds is not null).Sum(item => item.ManualActiveMilliseconds ?? 0);
        var crabActive = measurementSet.Measurements.Where(item => item.CrabActiveMilliseconds is not null).Sum(item => item.CrabActiveMilliseconds ?? 0);
        var hasActiveEditingMetric = measurementSet.Measurements.All(item => item.ManualActiveMilliseconds is not null && item.CrabActiveMilliseconds is not null) && manualActive > 0;
        var syntheticMilliseconds = measurementSet.Measurements.Where(item => item.SyntheticTypingMilliseconds is not null).Sum(item => item.SyntheticTypingMilliseconds ?? 0);
        var hasSyntheticMetric = measurementSet.Measurements.All(item => item.SyntheticTypingMilliseconds is not null) && syntheticMilliseconds > 0;

        return new DraftingProductivitySummary(
            measurementSet.Measurements,
            reduction,
            measurementSet.MeasurementType,
            string.IsNullOrWhiteSpace(measurementSet.Notes)
                ? "Formal validation with three relationship managers remains a pilot/demo-day activity."
                : measurementSet.Notes,
            measurementSet.MeasurementSetVersion,
            (int)Math.Round(manualMilliseconds / 1000d, MidpointRounding.AwayFromZero),
            (int)Math.Round(crabTotalMilliseconds / 1000d, MidpointRounding.AwayFromZero),
            measurementSet.ParticipantCount,
            measurementSet.ParticipantRole,
            manualMilliseconds,
            crabTotalMilliseconds,
            hasActiveEditingMetric ? DraftMeasurementCalculator.CalculateReductionPercentage(manualActive, crabActive) : null,
            hasSyntheticMetric ? syntheticMilliseconds : null,
            hasSyntheticMetric ? DraftMeasurementCalculator.CalculateReductionPercentage(syntheticMilliseconds, crabTotalMilliseconds) : null,
            DraftMeasurementCalculator.OfficialStandardWordsPerMinute,
            null);
    }

    private static void ValidateScenarioCoverage(DraftingMeasurementSet measurementSet)
    {
        if (measurementSet.Scenarios.Count == 0)
        {
            return;
        }

        var scenarioIds = measurementSet.Scenarios.Select(scenario => scenario.ScenarioId).ToArray();
        var duplicateScenarioIds = scenarioIds.GroupBy(id => id, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToArray();
        if (duplicateScenarioIds.Length > 0 || scenarioIds.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Drafting scenario IDs must be present and unique.", nameof(measurementSet));
        }

        var measurementIds = measurementSet.Measurements.Select(measurement => measurement.ScenarioId).ToArray();
        if (measurementIds.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Measurements for a predefined drafting set must include a scenario ID.", nameof(measurementSet));
        }

        var duplicateMeasurementIds = measurementIds.Cast<string>().GroupBy(id => id, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToArray();
        if (duplicateMeasurementIds.Length > 0)
        {
            throw new ArgumentException($"Duplicate drafting measurement scenario IDs: {string.Join(", ", duplicateMeasurementIds)}.", nameof(measurementSet));
        }

        var expectedIds = scenarioIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var measuredIds = measurementIds.Cast<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!expectedIds.SetEquals(measuredIds))
        {
            throw new ArgumentException("A completed drafting measurement set must include exactly one measurement for every predefined scenario.", nameof(measurementSet));
        }
    }
}
