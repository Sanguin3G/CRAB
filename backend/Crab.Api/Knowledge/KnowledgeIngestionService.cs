using System.Security.Cryptography;
using System.Text;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Microsoft.Extensions.Options;

namespace Crab.Api.Knowledge;

public sealed class KnowledgeIngestionService(
    KnowledgeManifestLoader manifestLoader,
    KnowledgePathResolver pathResolver,
    MarkdownKnowledgeChunker chunker,
    IGeminiEmbeddingService embeddingService,
    IKnowledgeDocumentStore documentStore,
    IOptions<AiOptions.KnowledgeOptions> options,
    ILogger<KnowledgeIngestionService> logger)
{
    private readonly AiOptions.KnowledgeOptions options = options.Value;

    public async Task<KnowledgeIngestionSummary> IngestAsync(
        CancellationToken cancellationToken = default)
    {
        var manifestPath = pathResolver.ResolveManifestPath(options.ManifestPath);
        var manifest = await manifestLoader.LoadAsync(manifestPath, cancellationToken);
        var summary = new MutableSummary();

        foreach (var source in manifest.Sources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            summary.Documents++;

            var sourcePath = KnowledgePathResolver.ResolveSourcePath(manifestPath, source.Path);
            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException(
                    $"Knowledge source '{source.SourceKey}' was not found at '{sourcePath}'.",
                    sourcePath);
            }

            var markdown = await File.ReadAllTextAsync(sourcePath, Encoding.UTF8, cancellationToken);
            var contentHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(markdown)))
                .ToLowerInvariant();
            var existing = await documentStore.FindAsync(source.SourceKey, cancellationToken);

            if (existing is not null &&
                string.Equals(existing.ContentHash, contentHash, StringComparison.Ordinal) &&
                string.Equals(existing.EmbeddingModel, options.EmbeddingModel, StringComparison.Ordinal) &&
                existing.EmbeddingDimensions == options.EmbeddingDimensions)
            {
                summary.Skipped++;
                logger.LogInformation(
                    "Knowledge source skipped. SourceKey={SourceKey}, Reason=Unchanged",
                    source.SourceKey);
                continue;
            }

            var drafts = chunker.Chunk(markdown);
            if (drafts.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Knowledge source '{source.SourceKey}' produced no non-empty chunks.");
            }

            var embeddingInputs = drafts
                .Select(draft => new KnowledgeEmbeddingInput(
                    string.IsNullOrWhiteSpace(draft.Heading)
                        ? source.Title
                        : $"{source.Title} — {draft.Heading}",
                    draft.Content))
                .ToArray();
            var embeddings = await embeddingService.EmbedDocumentsAsync(embeddingInputs, cancellationToken);

            ValidateEmbeddings(source.SourceKey, embeddings, drafts.Count);
            var wasUpdated = await documentStore.ReplaceAsync(
                new KnowledgeDocumentWrite(source, contentHash, drafts, embeddings),
                cancellationToken);

            if (wasUpdated)
            {
                summary.Updated++;
            }
            else
            {
                summary.Created++;
            }

            summary.Chunks += drafts.Count;
            logger.LogInformation(
                "Knowledge source ingested. SourceKey={SourceKey}, Chunks={ChunkCount}, Updated={Updated}",
                source.SourceKey,
                drafts.Count,
                wasUpdated);
        }

        return summary.ToResult();
    }

    private void ValidateEmbeddings(
        string sourceKey,
        IReadOnlyList<float[]> embeddings,
        int expectedCount)
    {
        if (embeddings.Count != expectedCount)
        {
            throw new InvalidOperationException(
                $"Embedding provider returned {embeddings.Count} vectors for source '{sourceKey}', expected {expectedCount}.");
        }

        if (embeddings.Any(embedding => embedding.Length != options.EmbeddingDimensions))
        {
            throw new InvalidOperationException(
                $"Embedding provider returned an invalid vector dimension for source '{sourceKey}'; expected {options.EmbeddingDimensions}.");
        }
    }

    private sealed class MutableSummary
    {
        public int Documents { get; set; }

        public int Created { get; set; }

        public int Updated { get; set; }

        public int Skipped { get; set; }

        public int Chunks { get; set; }

        public KnowledgeIngestionSummary ToResult() =>
            new(Documents, Created, Updated, Skipped, Chunks);
    }
}

public sealed record KnowledgeIngestionSummary(
    int Documents,
    int Created,
    int Updated,
    int Skipped,
    int Chunks);
