using System.Text.Json;
using System.Text.Json.Serialization;
using Crab.Contracts.Evaluation;

namespace Crab.Evaluation;

internal static class EvaluationReportWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task PublishAsync(EvaluationReport report, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        var timestamp = report.CompletedAtUtc.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        var immutablePath = CreateImmutablePath(outputDirectory, report.EvaluationSetVersion, timestamp);
        var temporaryPath = Path.Combine(outputDirectory, $".{Guid.NewGuid():N}.tmp");
        var latestTemporaryPath = Path.Combine(outputDirectory, ".latest.tmp");

        await WriteAsync(temporaryPath, report);
        File.Move(temporaryPath, immutablePath);

        await WriteAsync(latestTemporaryPath, report);
        File.Move(latestTemporaryPath, Path.Combine(outputDirectory, "latest.json"), overwrite: true);
    }

    public static async Task<EvaluationReport?> ReadLatestAsync(string outputDirectory)
    {
        var latestPath = Path.Combine(outputDirectory, "latest.json");
        if (!File.Exists(latestPath))
        {
            return null;
        }

        await using var stream = File.OpenRead(latestPath);
        return await JsonSerializer.DeserializeAsync<EvaluationReport>(stream, SerializerOptions);
    }

    private static string CreateImmutablePath(string outputDirectory, string evaluationSetVersion, string timestamp)
    {
        var basePath = Path.Combine(outputDirectory, $"{evaluationSetVersion}-{timestamp}");
        var candidate = $"{basePath}.json";
        for (var suffix = 2; File.Exists(candidate); suffix++)
        {
            candidate = $"{basePath}-{suffix}.json";
        }

        return candidate;
    }

    private static async Task WriteAsync(string path, EvaluationReport report)
    {
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, report, SerializerOptions);
    }
}
