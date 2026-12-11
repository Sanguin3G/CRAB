using System.Text.Json;
using System.Text.Json.Serialization;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Contracts.Evaluation;
using Microsoft.Extensions.Options;

namespace Crab.Api.Evaluation;

/// <summary>Reads the latest complete developer evaluation snapshot without a database schema.</summary>
public sealed class FileEvaluationReportReader(
    IHostEnvironment environment,
    IOptions<EvaluationOptions> options,
    ILogger<FileEvaluationReportReader> logger) : IEvaluationReportReader
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<EvaluationReport?> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        var configuredPath = options.Value.LatestReportPath;
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            return null;
        }

        var path = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.GetFullPath(configuredPath, environment.ContentRootPath);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return await JsonSerializer.DeserializeAsync<EvaluationReport>(stream, SerializerOptions, cancellationToken);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "The latest evaluation snapshot is invalid and will not be served.");
            return null;
        }
        catch (IOException exception)
        {
            logger.LogWarning(exception, "The latest evaluation snapshot could not be read.");
            return null;
        }
    }
}
