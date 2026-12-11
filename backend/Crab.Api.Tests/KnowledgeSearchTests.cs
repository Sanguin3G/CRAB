using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Api.Knowledge;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Crab.Api.Tests;

public sealed class KnowledgeSearchTests
{
    [Fact]
    public async Task Blank_query_is_rejected_before_embedding_or_database_access()
    {
        var search = CreateSearch();

        await Assert.ThrowsAsync<ArgumentException>(
            () => search.SearchAsync("  "));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task TopK_outside_policy_is_rejected(int topK)
    {
        var search = CreateSearch();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => search.SearchAsync("insurance", new KnowledgeSearchOptions(TopK: topK)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task Cosine_distance_outside_policy_is_rejected(double distance)
    {
        var search = CreateSearch();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => search.SearchAsync("insurance", new KnowledgeSearchOptions(MaxCosineDistance: distance)));
    }

    private static PgvectorKnowledgeSearch CreateSearch() =>
        new(
            null!,
            null!,
            Options.Create(new AiOptions.KnowledgeOptions()),
            NullLogger<PgvectorKnowledgeSearch>.Instance);
}
