using Crab.Api.Knowledge;

namespace Crab.Api.Tests;

public sealed class KnowledgeManifestTests
{
    [Fact]
    public async Task Manifest_loader_reads_source_metadata()
    {
        var path = Path.Combine(Path.GetTempPath(), $"crab-manifest-{Guid.NewGuid():N}.json");

        try
        {
            await File.WriteAllTextAsync(
                path,
                """
                {
                  "sources": [
                    {
                      "sourceKey": "insurance-demo-v1",
                      "path": "products/insurance.md",
                      "title": "Insurance demo",
                      "category": "insurance",
                      "productCode": "INS-001",
                      "version": "1.0"
                    }
                  ]
                }
                """);

            var manifest = await new KnowledgeManifestLoader().LoadAsync(path);

            var source = Assert.Single(manifest.Sources);
            Assert.Equal("insurance-demo-v1", source.SourceKey);
            Assert.Equal("products/insurance.md", source.Path);
            Assert.Equal("INS-001", source.ProductCode);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Manifest_loader_rejects_duplicate_source_keys()
    {
        var path = Path.Combine(Path.GetTempPath(), $"crab-manifest-{Guid.NewGuid():N}.json");

        try
        {
            await File.WriteAllTextAsync(
                path,
                """
                {
                  "sources": [
                    { "sourceKey": "duplicate", "path": "one.md", "title": "One" },
                    { "sourceKey": "duplicate", "path": "two.md", "title": "Two" }
                  ]
                }
                """);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => new KnowledgeManifestLoader().LoadAsync(path));

            Assert.Contains("duplicate", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
