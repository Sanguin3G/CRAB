using System.Text.Json;
using System.Text.Json.Serialization;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Contracts.Evaluation;
using Microsoft.Extensions.Options;

namespace Crab.Api.Evaluation;

/// <summary>Loads the immutable, source-controlled CRAB-DRAFT benchmark definition without exposing canonical reference text to the UI.</summary>
public sealed class DraftMeasurementBenchmarkProvider(
    IHostEnvironment environment,
    IOptions<EvaluationOptions> options)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private DraftMeasurementBenchmarkSource? cached;

    public async Task<DraftMeasurementBenchmark> GetAsync(CancellationToken cancellationToken = default)
    {
        var source = await GetSourceAsync(cancellationToken);
        return new DraftMeasurementBenchmark(
            source.MeasurementSetVersion,
            source.StandardWordsPerMinute,
            source.Scenarios.Select(MapPublicScenario).ToArray(),
            "Wall-clock drafting time is primary. Active editing and the 60-WPM synthetic baseline are diagnostic only.");
    }

    internal async Task<DraftMeasurementBenchmarkSource> GetSourceAsync(CancellationToken cancellationToken = default)
    {
        if (cached is not null)
        {
            return cached;
        }

        var configuredPath = options.Value.DraftingBenchmarkPath;
        var path = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.GetFullPath(configuredPath, environment.ContentRootPath);
        await using var stream = File.OpenRead(path);
        cached = await JsonSerializer.DeserializeAsync<DraftMeasurementBenchmarkSource>(stream, SerializerOptions, cancellationToken)
            ?? throw new InvalidDataException("The CRAB drafting benchmark definition is empty or invalid.");

        Validate(cached);
        return cached;
    }

    private static DraftMeasurementBenchmarkScenario MapPublicScenario(DraftMeasurementScenarioSource scenario) =>
        new(
            scenario.ScenarioId,
            scenario.Title,
            scenario.ArtifactType,
            scenario.Context,
            scenario.ConditionOrder,
            scenario.CrabPreparationPrompt,
            scenario.CrabDraftPrompt);

    private static void Validate(DraftMeasurementBenchmarkSource source)
    {
        if (string.IsNullOrWhiteSpace(source.MeasurementSetVersion) ||
            source.StandardWordsPerMinute != DraftMeasurementCalculator.OfficialStandardWordsPerMinute ||
            source.Scenarios.Count == 0)
        {
            throw new InvalidDataException("The CRAB drafting benchmark definition is incomplete or does not use the official 60-WPM standard.");
        }

        var duplicateIds = source.Scenarios.GroupBy(item => item.ScenarioId, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToArray();
        if (duplicateIds.Length > 0 || source.Scenarios.Any(item =>
                string.IsNullOrWhiteSpace(item.ScenarioId) ||
                string.IsNullOrWhiteSpace(item.Title) ||
                string.IsNullOrWhiteSpace(item.Context) ||
                string.IsNullOrWhiteSpace(item.CanonicalReference) ||
                item.ConditionOrder.Count != 2 ||
                item.ConditionOrder.Distinct().Count() != 2))
        {
            throw new InvalidDataException("Each drafting scenario must have a unique ID, context, canonical reference, and both prescribed conditions.");
        }
    }
}

internal sealed record DraftMeasurementBenchmarkSource(
    string MeasurementSetVersion,
    int StandardWordsPerMinute,
    IReadOnlyList<DraftMeasurementScenarioSource> Scenarios);

internal sealed record DraftMeasurementScenarioSource(
    string ScenarioId,
    string Title,
    string ArtifactType,
    string Context,
    IReadOnlyList<DraftMeasurementCondition> ConditionOrder,
    string CrabPreparationPrompt,
    string CrabDraftPrompt,
    string CanonicalReference);
