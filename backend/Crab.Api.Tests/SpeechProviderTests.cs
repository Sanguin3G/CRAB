using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Api.Speech;
using Crab.Contracts.Speech;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Crab.Api.Tests;

public sealed class SpeechProviderTests
{
    [Theory]
    [InlineData("auto", 0, null)]
    [InlineData("vi", 1, "vi-VN")]
    [InlineData("en", 1, "en-US")]
    public void Gemini_live_language_mapping_uses_explicit_provider_rules(string language, int expectedCount, string? expectedLanguage)
    {
        var mapped = GeminiLiveTokenService.MapLanguageCodes(language);

        Assert.Equal(expectedCount, mapped.Length);
        Assert.Equal(expectedLanguage, mapped.FirstOrDefault());
    }

    [Theory]
    [InlineData(".m4a", "audio/m4a")]
    [InlineData(".MP3", "audio/mpeg")]
    [InlineData(".wav", "audio/wav")]
    public void Gemini_audio_extensions_resolve_to_canonical_mime_types(string extension, string mimeType)
    {
        Assert.True(UploadedAudioFileTypes.IsSupported(extension, UploadedAudioTranscriptionProvider.GeminiTranscribe));
        Assert.Equal(mimeType, UploadedAudioFileTypes.MimeTypeFor(extension));
    }

    [Fact]
    public void Local_whisper_keeps_its_pcm_wav_boundary()
    {
        Assert.True(UploadedAudioFileTypes.IsSupported(".wav", UploadedAudioTranscriptionProvider.LocalWhisper));
        Assert.False(UploadedAudioFileTypes.IsSupported(".m4a", UploadedAudioTranscriptionProvider.LocalWhisper));
    }

    [Fact]
    public void Gemini_provider_is_unavailable_without_a_configured_gemini_key()
    {
        var provider = new GeminiTranscribeAudioProvider(
            Options.Create(new AiOptions { Provider = "Gemini" }),
            Options.Create(new SpeechOptions()),
            new TestHttpClientFactory(),
            NullLogger<GeminiTranscribeAudioProvider>.Instance);

        Assert.False(provider.IsAvailable);
    }

    [Fact]
    public async Task Uploaded_audio_provider_choices_are_independent_and_route_to_the_selected_provider()
    {
        var gemini = new FakeUploadedAudioProvider(UploadedAudioTranscriptionProvider.GeminiTranscribe, "Gemini transcript");
        var local = new FakeUploadedAudioProvider(UploadedAudioTranscriptionProvider.LocalWhisper, "Whisper transcript");
        var service = new UploadedAudioTranscriptionService([gemini, local]);

        Assert.True(service.IsAvailable(UploadedAudioTranscriptionProvider.GeminiTranscribe));
        Assert.True(service.IsAvailable(UploadedAudioTranscriptionProvider.LocalWhisper));
        var result = await service.TranscribeAsync(
            UploadedAudioTranscriptionProvider.LocalWhisper,
            new MemoryStream([1]),
            "audio.wav",
            "audio/wav");

        Assert.Equal("Whisper transcript", result.Text);
        Assert.Equal(0, gemini.InvocationCount);
        Assert.Equal(1, local.InvocationCount);
    }

    [Fact]
    public async Task Unknown_uploaded_audio_provider_is_unavailable_by_default()
    {
        var service = new UploadedAudioTranscriptionService([]);

        Assert.False(service.IsAvailable((UploadedAudioTranscriptionProvider)999));
        var exception = await Assert.ThrowsAsync<SpeechAudioException>(() =>
            service.TranscribeAsync((UploadedAudioTranscriptionProvider)999, new MemoryStream([1]), "audio.wav", "audio/wav"));
        Assert.Equal("The selected audio transcription provider is unavailable.", exception.Message);
    }

    private sealed class FakeUploadedAudioProvider(UploadedAudioTranscriptionProvider provider, string text) : IUploadedAudioTranscriptionProvider
    {
        public UploadedAudioTranscriptionProvider Provider { get; } = provider;

        public bool IsAvailable => true;

        public int InvocationCount { get; private set; }

        public Task<SpeechTranscriptionResult> TranscribeAsync(
            Stream audio,
            string fileName,
            string mimeType,
            string language = "auto",
            CancellationToken cancellationToken = default)
        {
            InvocationCount++;
            return Task.FromResult(new SpeechTranscriptionResult(text, language));
        }
    }

    [Fact]
    public void Gemini_interaction_step_content_is_extracted_without_logging_the_transcript()
    {
        using var interaction = JsonDocument.Parse("""
            {
              "status": "completed",
              "steps": [
                { "type": "message", "content": [ { "type": "output_text", "text": "Synthetic transcript." } ] }
              ]
            }
            """);

        Assert.Equal("Synthetic transcript.", GeminiTranscribeAudioProvider.ExtractTranscript(interaction.RootElement));
    }

    private sealed class TestHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
