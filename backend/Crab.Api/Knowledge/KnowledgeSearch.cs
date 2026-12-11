using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;

namespace Crab.Api.Knowledge;

public interface IKnowledgeSearch
{
    Task<IReadOnlyList<KnowledgeSearchResult>> SearchAsync(
        string query,
        KnowledgeSearchOptions? options = null,
        CancellationToken cancellationToken = default);
}

public sealed record KnowledgeSearchOptions(
    int? TopK = null,
    double? MaxCosineDistance = null,
    string? Category = null,
    string? ProductCode = null);

public sealed record KnowledgeSearchResult(
    Guid ChunkId,
    string Content,
    string SourceTitle,
    string SourceReference,
    string? Heading,
    string? ProductCode,
    string? Category,
    int ChunkIndex,
    double Distance);

public sealed class UnavailableKnowledgeSearch : IKnowledgeSearch
{
    public Task<IReadOnlyList<KnowledgeSearchResult>> SearchAsync(
        string query,
        KnowledgeSearchOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<KnowledgeSearchResult>>([]);
}

public sealed class PgvectorKnowledgeSearch(
    IDbContextFactory<CrabAiDbContext> dbContextFactory,
    IGeminiEmbeddingService embeddingService,
    IOptions<AiOptions.KnowledgeOptions> options,
    ILogger<PgvectorKnowledgeSearch> logger) : IKnowledgeSearch
{
    private readonly AiOptions.KnowledgeOptions options = options.Value;

    public async Task<IReadOnlyList<KnowledgeSearchResult>> SearchAsync(
        string query,
        KnowledgeSearchOptions? searchOptions = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new ArgumentException("Knowledge search query must not be blank.", nameof(query));
        }

        var topK = searchOptions?.TopK ?? options.TopK;
        var maxDistance = searchOptions?.MaxCosineDistance ?? options.MaxCosineDistance;
        if (topK is < 1 or > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(searchOptions), "Knowledge search TopK must be between 1 and 20.");
        }

        if (maxDistance is <= 0 or >= 2)
        {
            throw new ArgumentOutOfRangeException(nameof(searchOptions), "Knowledge search cosine distance must be between 0 and 2.");
        }

        var queryEmbedding = new Vector(
            await embeddingService.EmbedQueryAsync(query, cancellationToken));
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var category = string.IsNullOrWhiteSpace(searchOptions?.Category)
            ? null
            : searchOptions.Category;
        var productCode = string.IsNullOrWhiteSpace(searchOptions?.ProductCode)
            ? null
            : searchOptions.ProductCode;
        var candidates = await dbContext.Database.SqlQuery<KnowledgeSearchRow>($"""
            SELECT
                c."Id" AS "ChunkId",
                c."Content",
                d."Title" AS "SourceTitle",
                d."SourceReference",
                c."Heading",
                d."ProductCode",
                d."Category",
                c."ChunkIndex",
                c."Embedding" <=> {queryEmbedding} AS "Distance"
            FROM "knowledge_chunks" AS c
            INNER JOIN "knowledge_documents" AS d ON d."Id" = c."DocumentId"
            WHERE c."Embedding" <=> {queryEmbedding} <= {maxDistance}
              AND ({category}::text IS NULL OR LOWER(d."Category") = LOWER({category}::text))
              AND ({productCode}::text IS NULL OR LOWER(d."ProductCode") = LOWER({productCode}::text))
            ORDER BY c."Embedding" <=> {queryEmbedding}
            LIMIT {topK}
            """).ToListAsync(cancellationToken);
        var results = candidates
            .Select(candidate => new KnowledgeSearchResult(
                candidate.ChunkId,
                candidate.Content,
                candidate.SourceTitle,
                candidate.SourceReference,
                candidate.Heading,
                candidate.ProductCode,
                candidate.Category,
                candidate.ChunkIndex,
                candidate.Distance))
            .ToArray();
        logger.LogInformation(
            "Knowledge search completed. QueryLength={QueryLength}, Results={ResultCount}, TopK={TopK}, MaxCosineDistance={MaxCosineDistance}",
            query.Length,
            results.Length,
            topK,
            maxDistance);
        return results;
    }

    private sealed class KnowledgeSearchRow
    {
        public Guid ChunkId { get; init; }

        public string Content { get; init; } = string.Empty;

        public string SourceTitle { get; init; } = string.Empty;

        public string SourceReference { get; init; } = string.Empty;

        public string? Heading { get; init; }

        public string? ProductCode { get; init; }

        public string? Category { get; init; }

        public int ChunkIndex { get; init; }

        public double Distance { get; init; }
    }
}
