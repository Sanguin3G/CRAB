using Microsoft.EntityFrameworkCore;
using Pgvector;

namespace Crab.Api.Persistence;

public sealed class KnowledgeStorageProbe(
    IDbContextFactory<CrabAiDbContext> dbContextFactory,
    TimeProvider timeProvider)
{
    public async Task<KnowledgeStorageProbeResult> RunAsync(
        CancellationToken cancellationToken = default)
    {
        var sourceKey = $"storage-probe-{Guid.NewGuid():N}";
        var documentId = Guid.NewGuid();
        var chunkId = Guid.NewGuid();
        var now = timeProvider.GetUtcNow();

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var document = new KnowledgeDocumentEntity
        {
            Id = documentId,
            SourceKey = sourceKey,
            Title = "Day 7 storage probe",
            SourceReference = "diagnostic://day7-storage-probe",
            ContentHash = new string('0', 64),
            EmbeddingModel = "gemini-embedding-2",
            EmbeddingDimensions = 768,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Chunks =
            [
                new KnowledgeChunkEntity
                {
                    Id = chunkId,
                    ChunkIndex = 0,
                    Content = "Temporary vector persistence probe.",
                    Embedding = new Vector(new float[768]),
                    CreatedAtUtc = now
                }
            ]
        };

        dbContext.KnowledgeDocuments.Add(document);
        await dbContext.SaveChangesAsync(cancellationToken);

        var persisted = await dbContext.KnowledgeChunks
            .AsNoTracking()
            .SingleAsync(chunk => chunk.Id == chunkId, cancellationToken);
        var dimensions = persisted.Embedding.ToArray().Length;

        dbContext.KnowledgeDocuments.Remove(document);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new KnowledgeStorageProbeResult(
            dimensions,
            await dbContext.KnowledgeChunks.AnyAsync(chunk => chunk.Id == chunkId, cancellationToken));
    }
}

public sealed record KnowledgeStorageProbeResult(
    int EmbeddingDimensions,
    bool TemporaryRowRemains);
