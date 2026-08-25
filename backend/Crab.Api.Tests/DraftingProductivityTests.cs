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

    private static DraftingMeasurementSet CreateSet(IReadOnlyList<DraftingMeasurement> measurements) =>
        new(
            "CRAB-DRAFT-v1",
            "Internal RM",
            "Internal demonstration measurement",
            [],
            measurements);
}
