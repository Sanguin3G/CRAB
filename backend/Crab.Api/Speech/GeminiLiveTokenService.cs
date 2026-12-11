using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Contracts.Speech;
using Microsoft.Extensions.Options;

namespace Crab.Api.Speech;

public interface IGeminiLiveTokenService
{
    bool IsAvailable { get; }

    Task<GeminiLiveTokenResponse> CreateAsync(string language, CancellationToken cancellationToken = default);
}

/// <summary>
/// Mints a one-use constrained Gemini Live session. The server keeps the API
/// key; the browser receives only an opaque short-lived value for its direct
/// transcription WebSocket.
/// </summary>
public sealed class GeminiLiveTokenService(
    IOptions<AiOptions> aiOptions,
    IOptions<SpeechOptions> speechOptions,
    IHttpClientFactory httpClientFactory,
    TimeProvider timeProvider,
    ILogger<GeminiLiveTokenService> logger) : IGeminiLiveTokenService
{
    private readonly AiOptions ai = aiOptions.Value;
    private readonly SpeechOptions speech = speechOptions.Value;

    public bool IsAvailable =>
        string.Equals(ai.Provider, "Gemini", StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(ai.ApiKey);

    public async Task<GeminiLiveTokenResponse> CreateAsync(string language, CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            throw new GeminiLiveUnavailableException();
        }

        var now = timeProvider.GetUtcNow();
        var request = new GeminiLiveAuthTokenRequest(
            now.AddMinutes(1),
            now.AddMinutes(3),
            1,
            new GeminiLiveSetup(
                $"models/{speech.Gemini.LiveModel}",
                new GeminiLiveGenerationConfig(["TEXT"]),
                new GeminiLiveAudioTranscriptionConfig(MapLanguageCodes(language), speech.Gemini.CustomVocabulary, speech.Gemini.LiveMode),
                new GeminiLiveRealtimeInputConfig(new GeminiLiveAutomaticActivityDetection(true))));

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "auth_tokens")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("x-goog-api-key", ai.ApiKey);

        try
        {
            using var response = await httpClientFactory.CreateClient("GeminiLive")
                .SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Gemini Live token request was rejected. StatusCode={StatusCode}", (int)response.StatusCode);
                throw new GeminiLiveUnavailableException();
            }

            var token = await response.Content.ReadFromJsonAsync<GeminiLiveAuthTokenResponse>(cancellationToken);
            if (string.IsNullOrWhiteSpace(token?.Name))
            {
                logger.LogWarning("Gemini Live token response did not contain a usable constrained token.");
                throw new GeminiLiveUnavailableException();
            }

            return new GeminiLiveTokenResponse(token.Name, token.ExpireTime ?? now.AddMinutes(3));
        }
        catch (GeminiLiveUnavailableException)
        {
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or TaskCanceledException)
        {
            logger.LogWarning(exception, "Gemini Live token request failed. FailureType={FailureType}", exception.GetType().Name);
            throw new GeminiLiveUnavailableException();
        }
    }

    internal static string[] MapLanguageCodes(string language) => language switch
    {
        "auto" => [],
        "vi" => ["vi-VN"],
        "en" => ["en-US"],
        _ => throw new ArgumentOutOfRangeException(nameof(language), "Language must be auto, vi, or en.")
    };

    private sealed record GeminiLiveAuthTokenRequest(
        [property: JsonPropertyName("newSessionExpireTime")] DateTimeOffset NewSessionExpireTime,
        [property: JsonPropertyName("expireTime")] DateTimeOffset ExpireTime,
        [property: JsonPropertyName("uses")] int Uses,
        [property: JsonPropertyName("bidiGenerateContentSetup")] GeminiLiveSetup BidiGenerateContentSetup);

    private sealed record GeminiLiveSetup(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("generationConfig")] GeminiLiveGenerationConfig GenerationConfig,
        [property: JsonPropertyName("inputAudioTranscription")] GeminiLiveAudioTranscriptionConfig InputAudioTranscription,
        [property: JsonPropertyName("realtimeInputConfig")] GeminiLiveRealtimeInputConfig RealtimeInputConfig);

    private sealed record GeminiLiveGenerationConfig(
        [property: JsonPropertyName("responseModalities")] IReadOnlyList<string> ResponseModalities);

    private sealed record GeminiLiveAudioTranscriptionConfig(
        [property: JsonPropertyName("languageCodes")] IReadOnlyList<string> LanguageCodes,
        [property: JsonPropertyName("customVocabulary")] IReadOnlyList<string> CustomVocabulary,
        [property: JsonPropertyName("mode")] string Mode);

    private sealed record GeminiLiveRealtimeInputConfig(
        [property: JsonPropertyName("automaticActivityDetection")] GeminiLiveAutomaticActivityDetection AutomaticActivityDetection);

    private sealed record GeminiLiveAutomaticActivityDetection(
        [property: JsonPropertyName("disabled")] bool Disabled);

    private sealed record GeminiLiveAuthTokenResponse(
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("expireTime")] DateTimeOffset? ExpireTime);
}

public sealed class GeminiLiveUnavailableException : Exception;
