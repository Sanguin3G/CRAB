using Crab.Contracts.AI;

namespace Crab.Api.Configuration;

public sealed class AiOptions
{
    public const string SectionName = "AI";

    public string Provider { get; init; } = "Gemini";

    public string? ApiKey { get; init; }

    public CrabModelProfile DefaultProfile { get; init; } = CrabModelProfile.Economy;

    public AiModelOptions Models { get; init; } = new();

    public AiPostgresOptions Postgres { get; init; } = new();

    public KnowledgeOptions Knowledge { get; init; } = new();

    public string ResolveModel(CrabModelProfile profile) =>
        profile switch
        {
            CrabModelProfile.Economy => Models.Economy,
            CrabModelProfile.Demo => Models.Demo,
            _ => throw new ArgumentOutOfRangeException(nameof(profile), profile, "Unsupported CRAB model profile.")
        };

    public CrabModelProfile? ResolveProfile(string? modelId) =>
        modelId switch
        {
            _ when string.Equals(modelId, Models.Economy, StringComparison.Ordinal) => CrabModelProfile.Economy,
            _ when string.Equals(modelId, Models.Demo, StringComparison.Ordinal) => CrabModelProfile.Demo,
            _ => null
        };

    public sealed class AiModelOptions
    {
        public string Economy { get; init; } = "gemini-3.5-flash-lite";

        public string Demo { get; init; } = "gemini-3.6-flash";
    }

    public sealed class AiPostgresOptions
    {
        public bool Enabled { get; init; }

        public string? ConnectionString { get; init; }

        public bool AutoMigrate { get; init; }
    }

    public sealed class KnowledgeOptions
    {
        public const string SectionName = "Knowledge";

        public string ManifestPath { get; init; } = "vectorstore/knowledge-base/manifest.json";

        public string EmbeddingModel { get; init; } = "gemini-embedding-2";

        public int EmbeddingDimensions { get; init; } = 768;

        public int TopK { get; init; } = 5;

        public double MaxCosineDistance { get; init; } = 0.45;

        public int ChunkTargetCharacters { get; init; } = 1500;

        public int ChunkMaximumCharacters { get; init; } = 2000;

        public int ChunkOverlapCharacters { get; init; } = 200;
    }
}
