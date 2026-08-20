using System.Text.Json;

namespace Crab.Api.Knowledge;

public sealed record KnowledgeManifest(
    IReadOnlyList<KnowledgeManifestSource> Sources);

public sealed record KnowledgeManifestSource(
    string SourceKey,
    string Path,
    string Title,
    string? Category,
    string? ProductCode,
    string? Version);

public sealed class KnowledgeManifestLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = false
    };

    public async Task<KnowledgeManifest> LoadAsync(
        string manifestPath,
        CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(manifestPath);
        var manifest = await JsonSerializer.DeserializeAsync<KnowledgeManifest>(
            stream,
            JsonOptions,
            cancellationToken);

        if (manifest is null || manifest.Sources is null || manifest.Sources.Count == 0)
        {
            throw new InvalidOperationException($"Knowledge manifest '{manifestPath}' must contain at least one source.");
        }

        Validate(manifest, manifestPath);
        return manifest;
    }

    private static void Validate(KnowledgeManifest manifest, string manifestPath)
    {
        var duplicateSourceKeys = manifest.Sources
            .GroupBy(source => source.SourceKey, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();

        if (duplicateSourceKeys.Length > 0)
        {
            throw new InvalidOperationException(
                $"Knowledge manifest '{manifestPath}' contains duplicate source keys: {string.Join(", ", duplicateSourceKeys)}.");
        }

        foreach (var source in manifest.Sources)
        {
            if (string.IsNullOrWhiteSpace(source.SourceKey) ||
                string.IsNullOrWhiteSpace(source.Path) ||
                string.IsNullOrWhiteSpace(source.Title))
            {
                throw new InvalidOperationException(
                    $"Knowledge manifest '{manifestPath}' contains a source with missing sourceKey, path, or title.");
            }

            if (!source.Path.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Knowledge source '{source.SourceKey}' must reference a Markdown file.");
            }
        }
    }
}
