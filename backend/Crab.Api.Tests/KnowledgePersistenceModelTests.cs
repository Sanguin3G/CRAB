using Crab.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;

namespace Crab.Api.Tests;

public sealed class KnowledgePersistenceModelTests
{
    [Fact]
    public void Knowledge_model_maps_vector_768_and_document_chunk_relationship()
    {
        var options = new DbContextOptionsBuilder<CrabAiDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=crab_ai;Username=crab_app;Password=not-used",
                npgsqlOptions => npgsqlOptions.UseVector())
            .Options;

        using var dbContext = new CrabAiDbContext(options);
        var documentType = dbContext.Model.FindEntityType(typeof(KnowledgeDocumentEntity));
        var chunkType = dbContext.Model.FindEntityType(typeof(KnowledgeChunkEntity));
        var nonNullableDocumentType = documentType!;
        var nonNullableChunkType = chunkType!;

        Assert.Equal("knowledge_documents", nonNullableDocumentType.GetTableName());
        Assert.Equal("knowledge_chunks", nonNullableChunkType.GetTableName());
        var embeddingProperty = nonNullableChunkType.FindProperty(nameof(KnowledgeChunkEntity.Embedding));
        var sourceKeyProperty = nonNullableDocumentType.FindProperty(nameof(KnowledgeDocumentEntity.SourceKey));
        var documentIdProperty = nonNullableChunkType.FindProperty(nameof(KnowledgeChunkEntity.DocumentId));
        var chunkIndexProperty = nonNullableChunkType.FindProperty(nameof(KnowledgeChunkEntity.ChunkIndex));
        var sourceKeyIndex = nonNullableDocumentType.FindIndex([sourceKeyProperty!]);
        var chunkOrderIndex = nonNullableChunkType.FindIndex(
            [documentIdProperty!, chunkIndexProperty!]);

        Assert.Equal("vector(768)", embeddingProperty?.GetColumnType());
        Assert.NotNull(sourceKeyIndex);
        Assert.True(sourceKeyIndex.IsUnique);
        Assert.NotNull(chunkOrderIndex);
        Assert.True(chunkOrderIndex.IsUnique);
        Assert.NotNull(nonNullableChunkType.FindNavigation(nameof(KnowledgeChunkEntity.Document)));
    }
}
