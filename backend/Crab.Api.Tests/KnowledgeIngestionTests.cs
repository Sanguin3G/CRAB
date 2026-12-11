using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Api.Knowledge;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crab.Api.Tests;

public sealed class KnowledgeIngestionTests
{
    [Fact]
    public async Task Unchanged_source_is_skipped_without_reembedding()
    {
        var root = CreateSourceDirectory("Initial content.");

        try
        {
            var fakeEmbeddings = new FakeEmbeddingService();
            var store = new InMemoryKnowledgeDocumentStore();
            var service = CreateService(root, store, fakeEmbeddings);

            var first = await service.IngestAsync();
            var second = await service.IngestAsync();

            Assert.Equal(1, first.Created);
            Assert.Equal(0, first.Skipped);
            Assert.Equal(0, first.Updated);
            Assert.Equal(0, second.Created);
            Assert.Equal(1, second.Skipped);
            Assert.Equal(1, store.ReplaceCount);
            Assert.Equal(1, fakeEmbeddings.DocumentCallCount);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Changed_source_replaces_the_existing_document_once()
    {
        var root = CreateSourceDirectory("Initial content.");

        try
        {
            var store = new InMemoryKnowledgeDocumentStore();
            var fakeEmbeddings = new FakeEmbeddingService();
            var service = CreateService(root, store, fakeEmbeddings);

            await service.IngestAsync();
            await File.WriteAllTextAsync(
                Path.Combine(root, "knowledge.md"),
                "# Updated\n\nChanged content.");
            var result = await service.IngestAsync();

            Assert.Equal(1, result.Updated);
            Assert.Equal(0, result.Skipped);
            Assert.Equal(2, store.ReplaceCount);
            Assert.Equal(2, fakeEmbeddings.DocumentCallCount);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Invalid_embedding_dimension_is_rejected_before_store_write()
    {
        var root = CreateSourceDirectory("Initial content.");

        try
        {
            var store = new InMemoryKnowledgeDocumentStore();
            var service = CreateService(root, store, new FakeEmbeddingService(3));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.IngestAsync());

            Assert.Contains("invalid vector dimension", exception.Message, StringComparison.Ordinal);
            Assert.Equal(0, store.ReplaceCount);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static KnowledgeIngestionService CreateService(
        string root,
        InMemoryKnowledgeDocumentStore store,
        FakeEmbeddingService embeddings)
    {
        var manifestPath = Path.Combine(root, "manifest.json");
        var options = Options.Create(new AiOptions.KnowledgeOptions
        {
            ManifestPath = manifestPath,
            EmbeddingModel = "gemini-embedding-2",
            EmbeddingDimensions = 768,
            ChunkTargetCharacters = 1500,
            ChunkMaximumCharacters = 2000,
            ChunkOverlapCharacters = 200
        });
        var environment = new TestHostEnvironment(root);
        var loggerFactory = LoggerFactory.Create(_ => { });

        return new KnowledgeIngestionService(
            new KnowledgeManifestLoader(),
            new KnowledgePathResolver(environment),
            new MarkdownKnowledgeChunker(options),
            embeddings,
            store,
            options,
            loggerFactory.CreateLogger<KnowledgeIngestionService>());
    }

    private static string CreateSourceDirectory(string content)
    {
        var root = Directory.CreateTempSubdirectory("crab-knowledge-test-").FullName;
        File.WriteAllText(Path.Combine(root, "knowledge.md"), content);
        File.WriteAllText(
            Path.Combine(root, "manifest.json"),
            """
            {
              "sources": [
                {
                  "sourceKey": "demo-source",
                  "path": "knowledge.md",
                  "title": "Demo source",
                  "category": "demo",
                  "productCode": "DEMO-001",
                  "version": "1.0"
                }
              ]
            }
            """);
        return root;
    }

    private sealed class FakeEmbeddingService(int dimensions = 768) : IGeminiEmbeddingService
    {
        public int DocumentCallCount { get; private set; }

        public Task<IReadOnlyList<float[]>> EmbedDocumentsAsync(
            IReadOnlyList<KnowledgeEmbeddingInput> inputs,
            CancellationToken cancellationToken = default)
        {
            DocumentCallCount++;
            return Task.FromResult<IReadOnlyList<float[]>>(
                inputs.Select(_ => new float[dimensions]).ToArray());
        }

        public Task<float[]> EmbedQueryAsync(
            string query,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new float[dimensions]);
    }

    private sealed class InMemoryKnowledgeDocumentStore : IKnowledgeDocumentStore
    {
        private readonly Dictionary<string, KnowledgeDocumentState> documents = new(StringComparer.Ordinal);

        public int ReplaceCount { get; private set; }

        public Task<KnowledgeDocumentState?> FindAsync(
            string sourceKey,
            CancellationToken cancellationToken = default)
        {
            documents.TryGetValue(sourceKey, out var state);
            return Task.FromResult(state);
        }

        public Task<bool> ReplaceAsync(
            KnowledgeDocumentWrite write,
            CancellationToken cancellationToken = default)
        {
            var updated = documents.ContainsKey(write.Source.SourceKey);
            documents[write.Source.SourceKey] = new KnowledgeDocumentState(
                write.ContentHash,
                "gemini-embedding-2",
                768);
            ReplaceCount++;
            return Task.FromResult(updated);
        }
    }

    private sealed class TestHostEnvironment(string contentRootPath) : IHostEnvironment
    {
        public string ApplicationName { get; set; } = "Crab.Api.Tests";

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

        public string ContentRootPath { get; set; } = contentRootPath;

        public string EnvironmentName { get; set; } = "Test";
    }
}
