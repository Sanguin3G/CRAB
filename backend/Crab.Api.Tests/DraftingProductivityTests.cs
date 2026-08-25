using Crab.Contracts.Evaluation;
using Crab.Evaluation;

namespace Crab.Api.Tests;

public sealed class DraftingProductivityTests
{
    [Fact]
    public void Calculate_uses_weighted_totals_instead_of_averaging_scenario_percentages()
    {
        var summary = DraftingProductivityCalculator.Calculate(CreateSet(
        [
            new DraftingMeasurement("Short email", "EmailDraft", 100, 50, 0, "Internal RM"),
            new DraftingMeasurement("Long script", "CallScript", 1000, 900, 0, "Internal RM")
        ]));

        Assert.Equal(1100, summary.ManualSeconds);
        Assert.Equal(950, summary.CrabTotalSeconds);
        Assert.Equal(13.6m, summary.ReductionPercentage);
        Assert.Equal("CRAB-DRAFT-v1", summary.MeasurementSetVersion);
        Assert.False(summary.MeetsChallengeTarget);
    }

    [Fact]
    public void Calculate_rejects_zero_manual_time_and_negative_assistant_time()
    {
        var invalid = CreateSet(
        [
            new DraftingMeasurement("Invalid", "EmailDraft", 0, -1, 0, "Internal RM")
        ]);

        var exception = Assert.Throws<ArgumentException>(() => DraftingProductivityCalculator.Calculate(invalid));

        Assert.Contains("Invalid drafting measurement", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Measurement_exposes_total_time_and_scenario_reduction()
    {
        var measurement = new DraftingMeasurement("Follow-up", "EmailDraft", 240, 10, 50, "Internal RM");

        Assert.True(measurement.IsValid);
        Assert.Equal(60, measurement.CrabTotalSeconds);
        Assert.Equal(75.0m, measurement.ReductionPercentage);
    }

    [Fact]
    public void Calculate_rejects_empty_measurement_sets()
    {
        var exception = Assert.Throws<ArgumentException>(() => DraftingProductivityCalculator.Calculate(CreateSet([])));

        Assert.Contains("At least one drafting measurement", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Calculate_exposes_target_result_from_weighted_total()
    {
        var summary = DraftingProductivityCalculator.Calculate(CreateSet(
        [
            new DraftingMeasurement("Follow-up", "EmailDraft", 200, 20, 40, "Internal participant")
        ]));

        Assert.Equal(70.0m, summary.ReductionPercentage);
        Assert.True(summary.MeetsChallengeTarget);
    }

    [Fact]
    public void Calculate_rejects_duplicate_or_incomplete_predefined_scenario_measurements()
    {
        IReadOnlyList<DraftingMeasurementScenario> scenarios =
        [
            new DraftingMeasurementScenario("DRAFT-001", "Email", "EmailDraft", "Synthetic context"),
            new DraftingMeasurementScenario("DRAFT-002", "Script", "CallScript", "Synthetic context")
        ];
        IReadOnlyList<DraftingMeasurement> measurements =
        [
            new DraftingMeasurement("Email", "EmailDraft", 100, 20, 20, "Internal participant", ScenarioId: "DRAFT-001"),
            new DraftingMeasurement("Email repeat", "EmailDraft", 100, 20, 20, "Internal participant", ScenarioId: "DRAFT-001")
        ];
        var set = new DraftingMeasurementSet(
            "CRAB-DRAFT-v1",
            "Internal participant",
            "Internal single-user demonstration measurement",
            scenarios,
            measurements,
            ParticipantCount: 1,
            ParticipantRole: "Project evaluator / developer");

        var exception = Assert.Throws<ArgumentException>(() => DraftingProductivityCalculator.Calculate(set));

        Assert.Contains("Duplicate drafting measurement scenario IDs", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Calculate_rejects_missing_participant_attribution()
    {
        var set = new DraftingMeasurementSet(
            "CRAB-DRAFT-v1",
            "",
            "Internal single-user demonstration measurement",
            [],
            [new DraftingMeasurement("Follow-up", "EmailDraft", 100, 20, 20, "Internal participant")]);

        var exception = Assert.Throws<ArgumentException>(() => DraftingProductivityCalculator.Calculate(set));

        Assert.Contains("participant label", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Smart_timer_calculations_use_weighted_wall_clock_time_and_preserve_negative_synthetic_results()
    {
        var synthetic = DraftMeasurementCalculator.CalculateSyntheticTypingMilliseconds(600, 60);
        var reduction = DraftMeasurementCalculator.CalculateReductionPercentage(synthetic, 150_000);

        Assert.Equal(120_000, synthetic);
        Assert.Equal(-25.0m, reduction);
    }

    [Theory]
    [InlineData(60, 12_000)]
    [InlineData(40, 18_000)]
    [InlineData(80, 9_000)]
    public void Synthetic_typing_baseline_uses_five_characters_per_word(int wordsPerMinute, long expectedMilliseconds)
    {
        Assert.Equal(expectedMilliseconds, DraftMeasurementCalculator.CalculateSyntheticTypingMilliseconds(60, wordsPerMinute));
    }

    [Fact]
    public void Smart_timer_calculations_reject_invalid_baselines_and_durations()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DraftMeasurementCalculator.CalculateSyntheticTypingMilliseconds(10, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => DraftMeasurementCalculator.CalculateReductionPercentage(0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => DraftMeasurementCalculator.CalculateReductionPercentage(10, -1));
    }

    [Fact]
    public void Published_summary_uses_millisecond_precision_when_available()
    {
        var set = CreateSet(
        [
            new DraftingMeasurement(
                "Measured email",
                "EmailDraft",
                1,
                0,
                1,
                "Internal evaluator",
                ManualMilliseconds: 1050,
                CrabGenerateMilliseconds: 250,
                CrabEditMilliseconds: 275)
        ]);

        var summary = DraftingProductivityCalculator.Calculate(set);

        Assert.Equal(1050, summary.ManualMilliseconds);
        Assert.Equal(525, summary.CrabTotalMilliseconds);
        Assert.Equal(50.0m, summary.ReductionPercentage);
    }

    private static DraftingMeasurementSet CreateSet(IReadOnlyList<DraftingMeasurement> measurements) =>
        new(
            "CRAB-DRAFT-v1",
            "Internal RM",
            "Internal demonstration measurement",
            [],
            measurements,
            ParticipantCount: 1,
            ParticipantRole: "Project evaluator / developer");
}
