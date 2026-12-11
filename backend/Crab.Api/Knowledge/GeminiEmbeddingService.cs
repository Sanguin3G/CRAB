using Google.GenAI;
using Google.GenAI.Types;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Microsoft.Extensions.Options;

namespace Crab.Api.Knowledge;

public interface IGeminiEmbeddingService
{
    Task<IReadOnlyList<float[]>> EmbedDocumentsAsync(
        IReadOnlyList<KnowledgeEmbeddingInput> inputs,
        CancellationToken cancellationToken = default);

    Task<float[]> EmbedQueryAsync(
        string query,
        CancellationToken cancellationToken = default);
}

public sealed record KnowledgeEmbeddingInput(
    string Title,
    string Content);

public sealed class GeminiEmbeddingService(
    IOptions<AiOptions> aiOptions,
    IOptions<AiOptions.KnowledgeOptions> knowledgeOptions,
    ILogger<GeminiEmbeddingService> logger) : IGeminiEmbeddingService, IDisposable
{
    private readonly AiOptions aiOptions = aiOptions.Value;
    private readonly AiOptions.KnowledgeOptions knowledgeOptions = knowledgeOptions.Value;
    private readonly Lock sync = new();
    private Client? client;

    public async Task<IReadOnlyList<float[]>> EmbedDocumentsAsync(
        IReadOnlyList<KnowledgeEmbeddingInput> inputs,
        CancellationToken cancellationToken = default)
    {
        var embeddings = new List<float[]>(inputs.Count);

        foreach (var input in inputs)
        {
            embeddings.Add(await EmbedAsync(
                $"title: {input.Title} | text: {input.Content}",
                cancellationToken));
        }

        return embeddings;
    }

    public Task<float[]> EmbedQueryAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new ArgumentException("Knowledge search query must not be blank.", nameof(query));
        }

        return EmbedAsync($"task: search result | query: {query.Trim()}", cancellationToken);
    }

    private async Task<float[]> EmbedAsync(
        string formattedText,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(aiOptions.ApiKey))
        {
            throw new InvalidOperationException(
                "Gemini embedding is not configured. Set AI:ApiKey through user-secrets or an environment variable.");
        }

        var response = await GetClient().Models.EmbedContentAsync(
            knowledgeOptions.EmbeddingModel,
            formattedText,
            new EmbedContentConfig
            {
                OutputDimensionality = knowledgeOptions.EmbeddingDimensions
            },
            cancellationToken);

        var values = response.Embeddings?.FirstOrDefault()?.Values?
            .Select(value => (float)value)
            .ToArray();
        if (values is null || values.Length != knowledgeOptions.EmbeddingDimensions)
        {
            var actualDimensions = values?.Length ?? 0;
            throw new InvalidOperationException(
                $"Gemini returned an embedding with {actualDimensions} dimensions; expected {knowledgeOptions.EmbeddingDimensions}.");
        }

        logger.LogDebug(
            "Generated Gemini embedding. Model={Model}, Dimensions={Dimensions}, InputLength={InputLength}",
            knowledgeOptions.EmbeddingModel,
            values.Length,
            formattedText.Length);

        return values;
    }

    private Client GetClient()
    {
        lock (sync)
        {
            return client ??= new Client(apiKey: aiOptions.ApiKey);
        }
    }

    public void Dispose()
    {
        lock (sync)
        {
            (client as IDisposable)?.Dispose();
            client = null;
        }
    }
}
