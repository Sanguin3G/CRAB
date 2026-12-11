using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Api.Knowledge;
using Microsoft.Extensions.Options;

namespace Crab.Api.Tests;

public sealed class KnowledgeChunkerTests
{
    [Fact]
    public void Short_section_becomes_one_heading_aware_chunk()
    {
        var chunks = CreateChunker().Chunk("# Product\n\nThis is a short product description.");

        var chunk = Assert.Single(chunks);
        Assert.Equal(0, chunk.ChunkIndex);
        Assert.Equal("Product", chunk.Heading);
        Assert.Contains("Product\n\nThis is a short product description.", chunk.Content);
    }

    [Fact]
    public void Multiple_headings_are_ordered_and_empty_sections_are_ignored()
    {
        var chunks = CreateChunker().Chunk("# Empty\n\n## First\n\nFirst paragraph.\n\n## Empty too\n\n### Second\n\nSecond paragraph.");

        Assert.Equal(2, chunks.Count);
        Assert.Equal([0, 1], chunks.Select(chunk => chunk.ChunkIndex).ToArray());
        Assert.Equal("First", chunks[0].Heading);
        Assert.Equal("Second", chunks[1].Heading);
    }

    [Fact]
    public void Large_paragraph_is_bounded_with_deterministic_overlap()
    {
        var options = Options.Create(new AiOptions.KnowledgeOptions
        {
            ChunkTargetCharacters = 100,
            ChunkMaximumCharacters = 160,
            ChunkOverlapCharacters = 20
        });
        var markdown = $"# Long section\n\n{string.Join(' ', Enumerable.Repeat("protection-guidance", 80))}";
        var chunker = new MarkdownKnowledgeChunker(options);

        var first = chunker.Chunk(markdown);
        var second = chunker.Chunk(markdown);

        Assert.True(first.Count > 1);
        Assert.All(first, chunk => Assert.InRange(chunk.Content.Length, 1, 160));
        Assert.Equal(first.Select(chunk => chunk.Content), second.Select(chunk => chunk.Content));
        Assert.Contains("protection-guidance", first[1].Content);
    }

    [Fact]
    public void Paragraph_boundaries_are_preserved_before_hard_splitting()
    {
        var options = Options.Create(new AiOptions.KnowledgeOptions
        {
            ChunkTargetCharacters = 120,
            ChunkMaximumCharacters = 160,
            ChunkOverlapCharacters = 20
        });
        var markdown = "# Guidance\n\nFirst paragraph stays intact.\n\nSecond paragraph also stays intact.";

        var chunks = new MarkdownKnowledgeChunker(options).Chunk(markdown);

        var chunk = Assert.Single(chunks);
        Assert.Contains("First paragraph stays intact.", chunk.Content);
        Assert.Contains("Second paragraph also stays intact.", chunk.Content);
    }

    private static MarkdownKnowledgeChunker CreateChunker() =>
        new(Options.Create(new AiOptions.KnowledgeOptions
        {
            ChunkTargetCharacters = 1500,
            ChunkMaximumCharacters = 2000,
            ChunkOverlapCharacters = 200
        }));
}
