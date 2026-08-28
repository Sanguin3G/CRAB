using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Crab.Contracts.Auth;
using Microsoft.AspNetCore.Mvc.Testing;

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
    public async Task Anonymous_speech_request_is_rejected()
    {
        using var response = await client.PostAsync("/api/speech/transcribe", new MultipartFormDataContent());
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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
}
