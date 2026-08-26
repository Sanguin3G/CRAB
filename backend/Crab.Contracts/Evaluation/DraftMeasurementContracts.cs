namespace Crab.Contracts.Evaluation;

/// <summary>How a drafting timing run was captured. Derived metrics are always calculated by CRAB.</summary>
public enum DraftMeasurementCaptureMethod
{
    BuiltInTimer,
    ManualEntry
}

/// <summary>Participant classification for an honest productivity-measurement disclosure.</summary>
public enum DraftMeasurementParticipantType
{
    InternalEvaluator,
    RelationshipManager,
    Other
}

/// <summary>Lifecycle for a mutable drafting-measurement run.</summary>
public enum DraftMeasurementRunStatus
{
    Draft,
    InProgress,
    Complete,
    Published,
    Discarded
}

/// <summary>One timed condition within an official drafting scenario.</summary>
public enum DraftMeasurementCondition
{
    Manual,
    CrabAssisted
}

/// <summary>Safe public definition for a CRAB drafting benchmark scenario.</summary>
public sealed record DraftMeasurementBenchmarkScenario(
    string ScenarioId,
    string Title,
    string ArtifactType,
    string Context,
    IReadOnlyList<DraftMeasurementCondition> ConditionOrder,
    string CrabPreparationPrompt,
    string CrabDraftPrompt);

/// <summary>Source-controlled benchmark information available to the measurement runner.</summary>
public sealed record DraftMeasurementBenchmark(
    string Version,
    int StandardWordsPerMinute,
    IReadOnlyList<DraftMeasurementBenchmarkScenario> Scenarios,
    string MethodologyNote);

/// <summary>Creates a repeatable internal or RM drafting measurement run.</summary>
public sealed record CreateDraftMeasurementRunRequest(
    string ParticipantLabel,
    DraftMeasurementParticipantType ParticipantType,
    DraftMeasurementCaptureMethod CaptureMethod,
    string? ParticipantAlias = null);

/// <summary>One aggregate field duration. Contents and keystrokes are deliberately never captured.</summary>
public sealed record DraftMeasurementFieldTiming(string Field, long ActiveMilliseconds);

/// <summary>Browser- or manually-captured durations for one condition. Wall-clock time remains the primary measure.</summary>
public sealed record DraftMeasurementConditionTimingRequest(
    DraftMeasurementCondition Condition,
    long WallClockMilliseconds,
    long? ActiveEditingMilliseconds,
    long OffPageMilliseconds,
    bool PasteDetected,
    bool Interrupted,
    IReadOnlyList<DraftMeasurementFieldTiming>? FieldTimings = null,
    long? AiGenerationMilliseconds = null);

/// <summary>Compact result for an individual official scenario within a measurement run.</summary>
public sealed record DraftMeasurementScenarioResult(
    string ScenarioId,
    string Title,
    string ArtifactType,
    IReadOnlyList<DraftMeasurementCondition> ConditionOrder,
    DraftMeasurementConditionTimingRequest? Manual,
    DraftMeasurementConditionTimingRequest? CrabAssisted,
    bool IsComplete,
    decimal? HumanReductionPercentage,
    decimal? ActiveEditingReductionPercentage,
    long? SyntheticTypingMilliseconds,
    decimal? SyntheticReductionPercentage);

/// <summary>Safe persisted state for a repeated drafting productivity run.</summary>
public sealed record DraftMeasurementRun(
    Guid Id,
    string BenchmarkVersion,
    string ParticipantLabel,
    DraftMeasurementParticipantType ParticipantType,
    DraftMeasurementCaptureMethod CaptureMethod,
    int StandardWordsPerMinute,
    DraftMeasurementRunStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    DateTimeOffset? PublishedAtUtc,
    int Version,
    IReadOnlyList<DraftMeasurementScenarioResult> Scenarios,
    decimal? HumanReductionPercentage,
    decimal? ActiveEditingReductionPercentage,
    long? SyntheticTypingMilliseconds,
    decimal? SyntheticReductionPercentage,
    bool HasInterruptions,
    bool HasManualPaste,
    string? SafeMessage = null);

/// <summary>Safe summary for an unfinished or complete-but-unpublished measurement run.</summary>
public sealed record DraftMeasurementRunSummary(
    Guid Id,
    string BenchmarkVersion,
    string ParticipantLabel,
    DraftMeasurementParticipantType ParticipantType,
    DraftMeasurementCaptureMethod CaptureMethod,
    DraftMeasurementRunStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    int CompletedScenarioCount,
    int TotalScenarioCount,
    int Version,
    bool HasManualPaste = false,
    bool HasInterruptions = false);

/// <summary>Safe, read-only summary of a published drafting measurement retained for demo and comparison history.</summary>
public sealed record DraftMeasurementRunHistoryItem(
    Guid Id,
    string BenchmarkVersion,
    string ParticipantLabel,
    DraftMeasurementParticipantType ParticipantType,
    DraftMeasurementCaptureMethod CaptureMethod,
    DraftMeasurementRunStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    DateTimeOffset? PublishedAtUtc,
    int CompletedScenarioCount,
    int TotalScenarioCount,
    decimal? HumanReductionPercentage,
    decimal? ActiveEditingReductionPercentage,
    decimal? SyntheticReductionPercentage,
    long? SyntheticTypingMilliseconds,
    int StandardWordsPerMinute);

/// <summary>Calculates timing metrics without accepting user-supplied percentages or verdicts.</summary>
public static class DraftMeasurementCalculator
{
    public const int OfficialStandardWordsPerMinute = 60;

    public static long CalculateSyntheticTypingMilliseconds(int characterCount, int wordsPerMinute)
    {
        if (characterCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(characterCount));
        }

        if (wordsPerMinute is < 1 or > 240)
        {
            throw new ArgumentOutOfRangeException(nameof(wordsPerMinute), "Words per minute must be between 1 and 240.");
        }

        return (long)Math.Round(characterCount * 60_000d / (wordsPerMinute * 5d), MidpointRounding.AwayFromZero);
    }

    public static decimal CalculateReductionPercentage(long baselineMilliseconds, long comparisonMilliseconds)
    {
        if (baselineMilliseconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baselineMilliseconds), "A baseline duration must be positive.");
        }

        if (comparisonMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(comparisonMilliseconds));
        }

        return decimal.Round((baselineMilliseconds - comparisonMilliseconds) * 100m / baselineMilliseconds, 1);
    }
}
