using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;

namespace Crab.Api.Knowledge;

public interface IKnowledgeDocumentStore
{
    Task<KnowledgeDocumentState?> FindAsync(
        string sourceKey,
        CancellationToken cancellationToken = default);

    Task<bool> ReplaceAsync(
        KnowledgeDocumentWrite write,
        CancellationToken cancellationToken = default);
}

public sealed record KnowledgeDocumentState(
    string ContentHash,
    string EmbeddingModel,
    int EmbeddingDimensions);

public sealed record KnowledgeDocumentWrite(
    KnowledgeManifestSource Source,
    string ContentHash,
    IReadOnlyList<KnowledgeChunkDraft> Drafts,
    IReadOnlyList<float[]> Embeddings);

public sealed class KnowledgeDocumentStore(
    IDbContextFactory<CrabAiDbContext> dbContextFactory,
    IOptions<AiOptions.KnowledgeOptions> options,
    TimeProvider timeProvider) : IKnowledgeDocumentStore
{
    private readonly AiOptions.KnowledgeOptions options = options.Value;

    public async Task<KnowledgeDocumentState?> FindAsync(
        string sourceKey,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.KnowledgeDocuments
            .AsNoTracking()
            .Where(document => document.SourceKey == sourceKey)
            .Select(document => new KnowledgeDocumentState(
                document.ContentHash,
                document.EmbeddingModel,
                document.EmbeddingDimensions))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ReplaceAsync(
        KnowledgeDocumentWrite write,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var existing = await dbContext.KnowledgeDocuments
            .Include(document => document.Chunks)
            .SingleOrDefaultAsync(document => document.SourceKey == write.Source.SourceKey, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var documentId = existing?.Id ?? Guid.NewGuid();
        var createdAt = existing?.CreatedAtUtc ?? now;

        if (existing is not null)
        {
            dbContext.KnowledgeDocuments.Remove(existing);
            await dbContext.SaveChangesAsync(cancellationToken);
            dbContext.ChangeTracker.Clear();
        }

        var document = new KnowledgeDocumentEntity
        {
            Id = documentId,
            SourceKey = write.Source.SourceKey,
            Title = write.Source.Title,
            SourceReference = write.Source.Path,
            Category = write.Source.Category,
            ProductCode = write.Source.ProductCode,
            Version = write.Source.Version,
            ContentHash = write.ContentHash,
            EmbeddingModel = options.EmbeddingModel,
            EmbeddingDimensions = options.EmbeddingDimensions,
            CreatedAtUtc = createdAt,
            UpdatedAtUtc = now,
            Chunks = write.Drafts
                .Select((draft, index) => new KnowledgeChunkEntity
                {
                    Id = Guid.NewGuid(),
                    ChunkIndex = index,
                    Heading = draft.Heading,
                    Content = draft.Content,
                    Embedding = new Vector(write.Embeddings[index]),
                    CreatedAtUtc = now
                })
                .ToArray()
        };

        dbContext.KnowledgeDocuments.Add(document);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return existing is not null;
    }
}
