using System.Net;
using System.Text.Json;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Api.Speech;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Crab.Api.Tests;

public sealed class GeminiLiveTokenServiceTests
{
    [Fact]
    public async Task Create_async_requests_a_one_use_constrained_text_transcription_session()
    {
        var handler = new CapturingHandler();
        var service = new GeminiLiveTokenService(
            Options.Create(new AiOptions { ApiKey = "test-key" }),
            Options.Create(new SpeechOptions()),
            new SingleClientFactory(handler),
            TimeProvider.System,
            NullLogger<GeminiLiveTokenService>.Instance);

        var token = await service.CreateAsync("vi");

        Assert.Equal("auth_tokens/synthetic", token.Token);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("test-key", handler.ApiKey);
        using var request = JsonDocument.Parse(handler.Body);
        var root = request.RootElement;
        Assert.Equal(1, root.GetProperty("uses").GetInt32());
        var setup = root.GetProperty("bidiGenerateContentSetup");
        Assert.Equal("models/gemini-3.5-transcribe-live", setup.GetProperty("model").GetString());
        Assert.Equal("TEXT", setup.GetProperty("generationConfig").GetProperty("responseModalities")[0].GetString());
        var transcription = setup.GetProperty("inputAudioTranscription");
        Assert.Equal("vi-VN", transcription.GetProperty("languageCodes")[0].GetString());
        Assert.Equal("SMART", transcription.GetProperty("mode").GetString());
        Assert.True(setup.GetProperty("realtimeInputConfig").GetProperty("automaticActivityDetection").GetProperty("disabled").GetBoolean());
    }

    private sealed class SingleClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false)
        {
            BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/")
        };
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public string? ApiKey { get; private set; }
        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            ApiKey = request.Headers.GetValues("x-goog-api-key").Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"name\":\"auth_tokens/synthetic\",\"expireTime\":\"2026-09-03T10:00:00Z\"}")
            };
        }
    }
}
