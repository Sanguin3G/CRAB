using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Crab.Api.AI;
using Crab.Contracts.AI;
using Crab.Contracts.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crab.Api.Tests;

public sealed class AssistantSessionApiTests
{
    [Fact]
    public async Task Deleted_opaque_session_handle_cannot_be_restored()
    {
        var conversationId = Guid.NewGuid();
        await using var factory = new SessionWebApplicationFactory(conversationId);
        using var client = factory.CreateClient();
        await AuthenticateAsync(client);

        using var beforeDelete = await client.GetAsync($"/api/chat/sessions/{conversationId}");
        using var delete = await client.DeleteAsync($"/api/chat/sessions/{conversationId}");
        using var afterDelete = await client.GetAsync($"/api/chat/sessions/{conversationId}");

        Assert.Equal(HttpStatusCode.NoContent, beforeDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    private static async Task AuthenticateAsync(HttpClient client)
    {
        using var login = await client.PostAsJsonAsync("/api/auth/login", new DemoLoginRequest("rm-demo", "crab-rm-2026"));
        var result = await login.Content.ReadFromJsonAsync<DemoLoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result!.Token);
    }

    private sealed class SessionWebApplicationFactory(Guid conversationId) : CrabApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICrabAgentService>();
                services.AddSingleton<ICrabAgentService>(new DeletableAgentService(conversationId, "rm-demo-01"));
            });
        }
    }

    private sealed class DeletableAgentService(Guid conversationId, string ownerId) : ICrabAgentService
    {
        private bool exists = true;

        public Task<ChatResponse> SendAsync(ChatRequest request, string userId, string bearerToken, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Guid> EnsureConversationAsync(string userId, string bearerToken, CancellationToken cancellationToken = default) =>
            Task.FromResult(conversationId);

        public Task<CrmConversationContext?> GetConversationContextAsync(Guid requestedConversationId, CancellationToken cancellationToken = default) =>
            Task.FromResult<CrmConversationContext?>(null);

        public Task<bool> HasConversationAsync(Guid requestedConversationId, string userId) =>
            Task.FromResult(exists && requestedConversationId == conversationId && userId == ownerId);

        public Task<bool> DeleteConversationAsync(Guid requestedConversationId, string userId)
        {
            if (!exists || requestedConversationId != conversationId || userId != ownerId)
            {
                return Task.FromResult(false);
            }

            exists = false;
            return Task.FromResult(true);
        }
    }
}
