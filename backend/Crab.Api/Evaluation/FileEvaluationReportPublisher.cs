using System.Text.Json;
using System.Text.Json.Serialization;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Contracts.Evaluation;
using Microsoft.Extensions.Options;

namespace Crab.Api.Evaluation;

/// <summary>Writes an immutable augmented snapshot before atomically replacing only the latest report pointer.</summary>
public sealed class FileEvaluationReportPublisher(
    IHostEnvironment environment,
    IOptions<EvaluationOptions> options,
    IEvaluationReportReader reader) : IEvaluationReportPublisher
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task PublishDraftingProductivityAsync(
        DraftingProductivitySummary productivity,
        CancellationToken cancellationToken = default)
    {
        await PublishAugmentedAsync(
            latest => latest with { DraftingProductivity = productivity },
            "drafting",
            cancellationToken);
    }

    public async Task PublishDraftingSyntheticBaselineAsync(
        DraftingSyntheticBaseline baseline,
        CancellationToken cancellationToken = default)
    {
        await PublishAugmentedAsync(
            latest => latest with { DraftingSyntheticBaseline = baseline },
            "drafting-synthetic",
            cancellationToken);
    }

    private async Task PublishAugmentedAsync(
        Func<EvaluationReport, EvaluationReport> augment,
        string snapshotKind,
        CancellationToken cancellationToken)
    {
        var latest = await reader.GetLatestAsync(cancellationToken)
            ?? throw new DraftMeasurementValidationException("No completed CRAB evaluation snapshot is available to augment.");
        var latestPath = ResolvePath(options.Value.LatestReportPath);
        var outputDirectory = Path.GetDirectoryName(latestPath)
            ?? throw new DraftMeasurementValidationException("The evaluation output directory could not be resolved.");
        Directory.CreateDirectory(outputDirectory);

        var augmented = augment(latest);
        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        var immutablePath = CreateImmutablePath(outputDirectory, latest.EvaluationSetVersion, snapshotKind, timestamp);
        var temporaryImmutablePath = Path.Combine(outputDirectory, $".{Guid.NewGuid():N}.tmp");
        var temporaryLatestPath = Path.Combine(outputDirectory, ".latest.tmp");

        await WriteAsync(temporaryImmutablePath, augmented, cancellationToken);
        File.Move(temporaryImmutablePath, immutablePath);
        await WriteAsync(temporaryLatestPath, augmented, cancellationToken);
        File.Move(temporaryLatestPath, latestPath, overwrite: true);
    }

    private string ResolvePath(string configuredPath) => Path.IsPathRooted(configuredPath)
        ? configuredPath
        : Path.GetFullPath(configuredPath, environment.ContentRootPath);

    private static string CreateImmutablePath(string outputDirectory, string evaluationSetVersion, string snapshotKind, string timestamp)
    {
        var basePath = Path.Combine(outputDirectory, $"{evaluationSetVersion}-{snapshotKind}-{timestamp}");
        var candidate = $"{basePath}.json";
        for (var suffix = 2; File.Exists(candidate); suffix++)
        {
            candidate = $"{basePath}-{suffix}.json";
        }

        return candidate;
    }

    private static async Task WriteAsync(string path, EvaluationReport report, CancellationToken cancellationToken)
    {
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, report, SerializerOptions, cancellationToken);
    }
}
