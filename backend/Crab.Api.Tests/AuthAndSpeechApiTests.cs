using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Crab.Api.Speech;
using Crab.Contracts.Auth;
using Crab.Contracts.Speech;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace Crab.Api.Tests;

public sealed class AuthAndSpeechApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public AuthAndSpeechApiTests(WebApplicationFactory<Program> factory) => client = factory.CreateClient();

    [Theory]
    [InlineData("rm-demo", "Relationship Manager")]
    [InlineData("intern-demo", "Intern")]
    [InlineData("branch-manager-demo", "Branch Manager")]
    public async Task Login_returns_role_from_server_owned_demo_account(string username, string role)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new DemoLoginRequest(username, username switch
        {
            "rm-demo" => "crab-rm-2026",
            "intern-demo" => "crab-intern-2026",
            _ => "crab-manager-2026"
        }));
        var result = await response.Content.ReadFromJsonAsync<DemoLoginResponse>();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(role, result?.User.Role);
    }

    [Fact]
    public async Task Invalid_login_is_rejected()
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new DemoLoginRequest("rm-demo", "Branch Manager"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Tampered_bearer_token_is_rejected()
    {
        var validToken = CreateLoginToken(DateTime.UtcNow.AddMinutes(10));
        var tamperedToken = validToken[..^1] + (validToken[^1] == 'x' ? 'y' : 'x');
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tamperedToken);
        request.Headers.Add("X-Crab-Test-Anonymous", "true");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Expired_bearer_token_is_rejected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateLoginToken(DateTime.UtcNow.AddMinutes(-10)));
        request.Headers.Add("X-Crab-Test-Anonymous", "true");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_speech_request_is_rejected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/speech/transcribe")
        {
            Content = new MultipartFormDataContent()
        };
        request.Headers.Add("X-Crab-Test-Anonymous", "true");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_speech_status_request_is_rejected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/speech/status");
        request.Headers.Add("X-Crab-Test-Anonymous", "true");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_gemini_live_token_request_is_rejected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/speech/live-token")
        {
            Content = JsonContent.Create(new GeminiLiveTokenRequest("auto"))
        };
        request.Headers.Add("X-Crab-Test-Anonymous", "true");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Authorized_speech_status_reports_local_whisper_and_gemini_availability()
    {
        await using var factory = new SpeechWebApplicationFactory();
        using var speechClient = factory.CreateClient();
        await AuthenticateAsync(speechClient);

        using var response = await speechClient.GetAsync("/api/speech/status");
        var result = await response.Content.ReadFromJsonAsync<Crab.Contracts.Speech.SpeechProviderStatus>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(result?.LocalWhisperAvailable);
        Assert.False(result?.GeminiTranscribeConfigured);
        Assert.False(result?.GeminiLiveConfigured);
    }

    [Fact]
    public async Task Authorized_gemini_live_token_request_uses_the_requested_language()
    {
        await using var factory = new SpeechWebApplicationFactory();
        factory.LiveTokenService.IsAvailable = true;
        using var speechClient = factory.CreateClient();
        await AuthenticateAsync(speechClient);

        using var response = await speechClient.PostAsJsonAsync("/api/speech/live-token", new GeminiLiveTokenRequest("vi"));
        var token = await response.Content.ReadFromJsonAsync<GeminiLiveTokenResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("synthetic-constrained-token", token?.Token);
        Assert.Equal("vi", factory.LiveTokenService.LastLanguage);
    }

    [Fact]
    public async Task Gemini_live_token_request_rejects_invalid_language_without_minting()
    {
        await using var factory = new SpeechWebApplicationFactory();
        factory.LiveTokenService.IsAvailable = true;
        using var speechClient = factory.CreateClient();
        await AuthenticateAsync(speechClient);

        using var response = await speechClient.PostAsJsonAsync("/api/speech/live-token", new GeminiLiveTokenRequest("fr"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(factory.LiveTokenService.LastLanguage);
    }

    [Fact]
    public async Task Gemini_live_token_request_reports_safe_unavailability()
    {
        await using var factory = new SpeechWebApplicationFactory();
        using var speechClient = factory.CreateClient();
        await AuthenticateAsync(speechClient);

        using var response = await speechClient.PostAsJsonAsync("/api/speech/live-token", new GeminiLiveTokenRequest("auto"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Authorized_speech_request_rejects_invalid_language_without_loading_model()
    {
        var login = await client.PostAsJsonAsync("/api/auth/login", new DemoLoginRequest("intern-demo", "crab-intern-2026"));
        var token = (await login.Content.ReadFromJsonAsync<DemoLoginResponse>())!.Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var content = new MultipartFormDataContent { { new ByteArrayContent(new byte[] { 1, 2, 3 }), "audio", "recording.wav" }, { new StringContent("fr"), "language" } };
        using var response = await client.PostAsync("/api/speech/transcribe", content);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Authorized_valid_wav_is_transcribed_by_the_in_memory_service()
    {
        await using var factory = new SpeechWebApplicationFactory();
        using var speechClient = factory.CreateClient();
        await AuthenticateAsync(speechClient);
        using var content = CreateAudioRequest(CreatePcmWav(seconds: 1), "auto");

        using var response = await speechClient.PostAsync("/api/speech/transcribe", content);
        var result = await response.Content.ReadFromJsonAsync<Crab.Api.Speech.SpeechTranscriptionResult>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Synthetic transcript", result?.Text);
        Assert.Equal(1, factory.TranscriptionService.InvocationCount);
        Assert.Equal("auto", factory.TranscriptionService.LastLanguage);
    }

    [Fact]
    public async Task Authorized_empty_audio_is_rejected_without_invoking_transcription()
    {
        await using var factory = new SpeechWebApplicationFactory();
        using var speechClient = factory.CreateClient();
        await AuthenticateAsync(speechClient);
        using var content = CreateAudioRequest([], "auto");

        using var response = await speechClient.PostAsync("/api/speech/transcribe", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, factory.TranscriptionService.InvocationCount);
    }

    [Fact]
    public async Task Authorized_invalid_wav_is_rejected_without_invoking_transcription()
    {
        await using var factory = new SpeechWebApplicationFactory();
        using var speechClient = factory.CreateClient();
        await AuthenticateAsync(speechClient);
        using var content = CreateAudioRequest([1, 2, 3], "en");

        using var response = await speechClient.PostAsync("/api/speech/transcribe", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, factory.TranscriptionService.InvocationCount);
    }

    [Fact]
    public async Task Authorized_truncated_wav_is_rejected_without_invoking_transcription()
    {
        await using var factory = new SpeechWebApplicationFactory();
        using var speechClient = factory.CreateClient();
        await AuthenticateAsync(speechClient);
        var completeWav = CreatePcmWav(seconds: 1);
        using var content = CreateAudioRequest(completeWav[..100], "auto");

        using var response = await speechClient.PostAsync("/api/speech/transcribe", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, factory.TranscriptionService.InvocationCount);
    }

    [Fact]
    public async Task Authorized_wav_over_60_seconds_is_rejected_without_invoking_transcription()
    {
        await using var factory = new SpeechWebApplicationFactory();
        using var speechClient = factory.CreateClient();
        await AuthenticateAsync(speechClient);
        using var content = CreateAudioRequest(CreatePcmWav(seconds: 61), "vi");

        using var response = await speechClient.PostAsync("/api/speech/transcribe", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, factory.TranscriptionService.InvocationCount);
    }

    private static async Task AuthenticateAsync(HttpClient target)
    {
        using var login = await target.PostAsJsonAsync("/api/auth/login", new DemoLoginRequest("intern-demo", "crab-intern-2026"));
        var token = (await login.Content.ReadFromJsonAsync<DemoLoginResponse>())!.Token;
        target.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private static MultipartFormDataContent CreateAudioRequest(byte[] wav, string language)
    {
        var audio = new ByteArrayContent(wav);
        audio.Headers.ContentType = new("audio/wav");
        return new MultipartFormDataContent
        {
            { audio, "audio", "recording.wav" },
            { new StringContent(language), "language" }
        };
    }

    private static string CreateLoginToken(DateTime expiresAtUtc)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("testing-only-crab-demo-signing-key-please-do-not-use"));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "CRAB.Demo",
            audience: "CRAB.Demo.Client",
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, "rm-demo-01"),
                new Claim(ClaimTypes.Name, "Test Relationship Manager"),
                new Claim(ClaimTypes.Role, "Relationship Manager")
            ],
            expires: expiresAtUtc,
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static byte[] CreatePcmWav(int seconds)
    {
        var dataLength = checked(seconds * 16_000 * 2);
        var wav = new byte[44 + dataLength];
        using var stream = new MemoryStream(wav);
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF".Select(character => (byte)character).ToArray());
        writer.Write(36 + dataLength);
        writer.Write("WAVEfmt ".Select(character => (byte)character).ToArray());
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(16_000);
        writer.Write(32_000);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data".Select(character => (byte)character).ToArray());
        writer.Write(dataLength);
        return wav;
    }

    private sealed class SpeechWebApplicationFactory : WebApplicationFactory<Program>
    {
        public FakeSpeechTranscriptionService TranscriptionService { get; } = new();
        public FakeGeminiLiveTokenService LiveTokenService { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AI:ApiKey"] = string.Empty
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ISpeechTranscriptionService>();
                services.AddSingleton<ISpeechTranscriptionService>(TranscriptionService);
                services.RemoveAll<IGeminiLiveTokenService>();
                services.AddSingleton<IGeminiLiveTokenService>(LiveTokenService);
            });
        }
    }

    private sealed class FakeGeminiLiveTokenService : IGeminiLiveTokenService
    {
        public bool IsAvailable { get; set; }
        public string? LastLanguage { get; private set; }

        public Task<GeminiLiveTokenResponse> CreateAsync(string language, CancellationToken cancellationToken = default)
        {
            if (!IsAvailable)
            {
                throw new GeminiLiveUnavailableException();
            }

            LastLanguage = language;
            return Task.FromResult(new GeminiLiveTokenResponse("synthetic-constrained-token", DateTimeOffset.UtcNow.AddMinutes(1)));
        }
    }

    private sealed class FakeSpeechTranscriptionService : ISpeechTranscriptionService
    {
        public bool IsAvailable => true;

        public int InvocationCount { get; private set; }
        public string? LastLanguage { get; private set; }

        public Task<Crab.Api.Speech.SpeechTranscriptionResult> TranscribeAsync(Stream wavAudio, string language, CancellationToken cancellationToken = default)
        {
            InvocationCount++;
            LastLanguage = language;
            return Task.FromResult(new Crab.Api.Speech.SpeechTranscriptionResult("Synthetic transcript", language, 1000));
        }
    }
}
