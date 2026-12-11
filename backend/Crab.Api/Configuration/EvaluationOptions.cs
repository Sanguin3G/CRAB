using Crab.Integration.Configuration;
namespace Crab.Api.Configuration;

/// <summary>Configuration for reading developer-published CRAB evaluation snapshots.</summary>
public sealed class EvaluationOptions
{
    public const string SectionName = "Evaluation";

    /// <summary>Path relative to the API content root unless absolute.</summary>
    public string LatestReportPath { get; init; } = "../../artifacts/evaluation/latest.json";

    /// <summary>Source-controlled CRAB-DRAFT benchmark definition used by the interactive measurement runner.</summary>
    public string DraftingBenchmarkPath { get; init; } = "../../evaluation/productivity/CRAB-DRAFT-v1.json";
}
