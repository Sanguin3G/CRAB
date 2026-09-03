using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Crab.Contracts.AI;
using Crab.Contracts;
using Crab.Contracts.Crm;
using Crab.Contracts.Customers;
using Crab.Contracts.Campaigns;
using Crab.Contracts.Email;
using Crab.Contracts.Reminders;
using Crab.Contracts.Evaluation;
using Crab.Contracts.Insights;
using Crab.Contracts.Knowledge;
using Crab.Contracts.Auth;
using Crab.Contracts.Speech;
using Crab.Web.Preferences;
using Microsoft.AspNetCore.WebUtilities;

namespace Crab.Web.ApiClients;

public sealed class CrabApiClient(HttpClient httpClient, DemoAuthSession authSession)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<SystemInfoResponse> GetSystemInfoAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetRequiredAsync<SystemInfoResponse>(
            "/api/system/info",
            cancellationToken);
    }

    public async Task<DemoLoginResponse> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        using var response = await PostAsJsonAsync("/api/auth/login", new DemoLoginRequest(username, password), cancellationToken);
        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<DemoLoginResponse>(response, cancellationToken);
    }

    public async Task<AuthenticatedUser> GetCurrentUserAsync(CancellationToken cancellationToken = default) =>
        await GetRequiredAsync<AuthenticatedUser>("/api/auth/me", cancellationToken);

    public async Task<SpeechTranscriptionResult> TranscribeAsync(Stream wavStream, string language, CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        using var audio = new StreamContent(wavStream);
        audio.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
        content.Add(audio, "audio", "recording.wav");
        content.Add(new StringContent(language), "language");
        using var response = await PostAsync("/api/speech/transcribe", content, cancellationToken);
        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<SpeechTranscriptionResult>(response, cancellationToken);
    }

    public Task<SpeechProviderStatus> GetSpeechProviderStatusAsync(
        CancellationToken cancellationToken = default) =>
        GetRequiredAsync<SpeechProviderStatus>("/api/speech/status", cancellationToken);

    public async Task<GeminiLiveTokenResponse> CreateGeminiLiveTokenAsync(
        string language,
        CancellationToken cancellationToken = default)
    {
        using var response = await PostAsJsonAsync(
            "/api/speech/live-token",
            new GeminiLiveTokenRequest(language),
            cancellationToken);
        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<GeminiLiveTokenResponse>(response, cancellationToken);
    }

    public async Task<CrmProviderStatus> GetCrmProviderStatusAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetRequiredAsync<CrmProviderStatus>(
            "/api/crm/status",
            cancellationToken);
    }

    public async Task<CrmMcpStatus> GetCrmMcpStatusAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetRequiredAsync<CrmMcpStatus>(
            "/api/mcp/status",
            cancellationToken);
    }

    public async Task<IReadOnlyList<CustomerSummary>> SearchCustomersAsync(
        string? query,
        bool maturingWithinThirtyDays,
        int limit = 25,
        CancellationToken cancellationToken = default)
    {
        var queryParameters = new List<KeyValuePair<string, string?>>
        {
            new("limit", limit.ToString(System.Globalization.CultureInfo.InvariantCulture))
        };

        if (!string.IsNullOrWhiteSpace(query))
        {
            queryParameters.Add(new("query", query.Trim()));
        }

        if (maturingWithinThirtyDays)
        {
            queryParameters.Add(new("maturingWithinDays", "30"));
        }

        var requestUri = QueryHelpers.AddQueryString("/api/customers", queryParameters);
        return await GetRequiredAsync<IReadOnlyList<CustomerSummary>>(
            requestUri,
            cancellationToken);
    }

    public async Task<CustomerDetails?> GetCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"/api/customers/{Uri.EscapeDataString(customerId)}";
        using var response = await GetAsync(requestUri, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<CustomerDetails>(response, cancellationToken);
    }

    public async Task<IReadOnlyList<CustomerInteraction>?> GetInteractionsAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"/api/customers/{Uri.EscapeDataString(customerId)}/interactions";
        using var response = await GetAsync(requestUri, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<IReadOnlyList<CustomerInteraction>>(response, cancellationToken);
    }

    public async Task<IReadOnlyList<CustomerOpportunity>?> GetOpportunitiesAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"/api/customers/{Uri.EscapeDataString(customerId)}/opportunities";
        using var response = await GetAsync(requestUri, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<IReadOnlyList<CustomerOpportunity>>(response, cancellationToken);
    }

    public async Task<IReadOnlyList<CampaignSummary>?> GetCustomerCampaignsAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"/api/customers/{Uri.EscapeDataString(customerId)}/campaigns";
        using var response = await GetAsync(requestUri, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<IReadOnlyList<CampaignSummary>>(response, cancellationToken);
    }

    public async Task<ChatResponse> SendChatAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await PostAsJsonAsync(
            "/api/chat",
            request,
            cancellationToken);

        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<ChatResponse>(response, cancellationToken);
    }

    public async Task<ConversationAttachmentUploadResponse> UploadAttachmentAsync(
        Stream input,
        string fileName,
        string mimeType,
        Guid? conversationId,
        UploadedAudioTranscriptionProvider provider,
        CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        using var file = new StreamContent(input);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(string.IsNullOrWhiteSpace(mimeType) ? "application/octet-stream" : mimeType);
        content.Add(file, "file", fileName);
        if (conversationId is Guid id) content.Add(new StringContent(id.ToString("D")), "conversationId");
        content.Add(new StringContent(provider.ToString()), "provider");
        using var response = await PostAsync("/api/chat/attachments", content, cancellationToken);
        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<ConversationAttachmentUploadResponse>(response, cancellationToken);
    }

    public async Task DeleteAttachmentAsync(Guid conversationId, Guid attachmentId, CancellationToken cancellationToken = default)
    {
        using var response = await DeleteAsync($"/api/chat/attachments/{conversationId:D}/{attachmentId:D}", cancellationToken);
        if (response.StatusCode is System.Net.HttpStatusCode.NoContent or System.Net.HttpStatusCode.NotFound) return;
        await EnsureSuccessAsync(response);
    }

    public async Task<bool> HasConversationSessionAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        using var response = await GetAsync($"/api/chat/sessions/{conversationId:D}", cancellationToken);
        return response.StatusCode switch
        {
            System.Net.HttpStatusCode.NoContent => true,
            System.Net.HttpStatusCode.NotFound => false,
            _ => throw new CrabApiClientException(
                (int)response.StatusCode,
                $"Conversation session probe failed with status {(int)response.StatusCode}.")
        };
    }

    public async Task DeleteConversationSessionAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        using var response = await DeleteAsync($"/api/chat/sessions/{conversationId:D}", cancellationToken);
        if (response.StatusCode is System.Net.HttpStatusCode.NoContent or System.Net.HttpStatusCode.NotFound)
        {
            return;
        }

        await EnsureSuccessAsync(response);
    }

    public async Task<EvaluationReport> GetEvaluationReportAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetRequiredAsync<EvaluationReport>(
            "/api/evaluation/report",
            cancellationToken);
    }

    public async Task<DraftMeasurementBenchmark> GetDraftMeasurementBenchmarkAsync(CancellationToken cancellationToken = default) =>
        await GetRequiredAsync<DraftMeasurementBenchmark>("/api/evaluation/drafting/benchmark", cancellationToken);

    public async Task<IReadOnlyList<DraftMeasurementRunSummary>> GetOpenDraftMeasurementRunsAsync(CancellationToken cancellationToken = default) =>
        await GetRequiredAsync<IReadOnlyList<DraftMeasurementRunSummary>>("/api/evaluation/drafting/runs/open", cancellationToken);

    public async Task<IReadOnlyList<DraftMeasurementRunHistoryItem>> GetDraftMeasurementHistoryAsync(CancellationToken cancellationToken = default) =>
        await GetRequiredAsync<IReadOnlyList<DraftMeasurementRunHistoryItem>>("/api/evaluation/drafting/runs/history", cancellationToken);

    public async Task<DraftMeasurementRun> CreateDraftMeasurementRunAsync(
        CreateDraftMeasurementRunRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await PostAsJsonAsync("/api/evaluation/drafting/runs", request, cancellationToken);
        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<DraftMeasurementRun>(response, cancellationToken);
    }

    public async Task<DraftMeasurementRun> GetDraftMeasurementRunAsync(Guid runId, CancellationToken cancellationToken = default) =>
        await GetRequiredAsync<DraftMeasurementRun>($"/api/evaluation/drafting/runs/{runId}", cancellationToken);

    public async Task<DraftMeasurementRun> RecordDraftMeasurementConditionAsync(
        Guid runId,
        string scenarioId,
        int expectedVersion,
        DraftMeasurementConditionTimingRequest request,
        CancellationToken cancellationToken = default)
    {
        var path = $"/api/evaluation/drafting/runs/{runId}/scenarios/{Uri.EscapeDataString(scenarioId)}/condition?expectedVersion={expectedVersion}";
        using var response = await PutAsJsonAsync(path, request, cancellationToken);
        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<DraftMeasurementRun>(response, cancellationToken);
    }

    public async Task<DraftMeasurementRun> PublishDraftMeasurementRunAsync(
        Guid runId,
        int expectedVersion,
        CancellationToken cancellationToken = default)
    {
        using var response = await PostAsync($"/api/evaluation/drafting/runs/{runId}/publish?expectedVersion={expectedVersion}", null, cancellationToken);
        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<DraftMeasurementRun>(response, cancellationToken);
    }

    public async Task<DraftMeasurementRun> DiscardDraftMeasurementRunAsync(
        Guid runId,
        int expectedVersion,
        CancellationToken cancellationToken = default)
    {
        using var response = await DeleteAsync($"/api/evaluation/drafting/runs/{runId}?expectedVersion={expectedVersion}", cancellationToken);
        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<DraftMeasurementRun>(response, cancellationToken);
    }

    public async Task<ApprovedEmailDraftResult> SendApprovedEmailAsync(
        ApprovedEmailDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await PostAsJsonAsync(
            "/api/email/send",
            request,
            cancellationToken);

        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<ApprovedEmailDraftResult>(response, cancellationToken);
    }

    public async Task<ReminderSummary> CreateReminderAsync(
        CreateReminderRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await PostAsJsonAsync(
            "/api/reminders",
            request,
            cancellationToken);

        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<ReminderSummary>(response, cancellationToken);
    }

    public async Task<IReadOnlyList<ReminderSummary>> GetActiveRemindersAsync(
        CancellationToken cancellationToken = default) =>
        await GetRequiredAsync<IReadOnlyList<ReminderSummary>>(
            "/api/reminders/active",
            cancellationToken);

    public async Task<IReadOnlyList<ReminderSummary>> GetRemindersAsync(
        CancellationToken cancellationToken = default) =>
        await GetRequiredAsync<IReadOnlyList<ReminderSummary>>(
            "/api/reminders",
            cancellationToken);

    public Task<RelationshipInsightsSummary> GetRelationshipInsightsAsync(
        CancellationToken cancellationToken = default) =>
        GetRequiredAsync<RelationshipInsightsSummary>(
            "/api/relationship-insights",
            cancellationToken);

    public Task<IReadOnlyList<KnowledgeDocumentCatalogItem>> GetKnowledgeAsync(
        string? query = null,
        string? category = null,
        CancellationToken cancellationToken = default)
    {
        var queryParameters = new List<KeyValuePair<string, string?>>();
        if (!string.IsNullOrWhiteSpace(query))
        {
            queryParameters.Add(new("query", query.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            queryParameters.Add(new("category", category.Trim()));
        }

        var requestUri = queryParameters.Count == 0
            ? "/api/knowledge"
            : QueryHelpers.AddQueryString("/api/knowledge", queryParameters);
        return GetRequiredAsync<IReadOnlyList<KnowledgeDocumentCatalogItem>>(requestUri, cancellationToken);
    }

    public async Task<ReminderSummary?> CompleteReminderAsync(
        Guid reminderId,
        CancellationToken cancellationToken = default)
    {
        using var response = await PostAsync(
            $"/api/reminders/{reminderId}/complete",
            content: null,
            cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<ReminderSummary>(response, cancellationToken);
    }

    public async Task<ReminderSummary?> ReopenReminderAsync(
        Guid reminderId,
        CancellationToken cancellationToken = default)
    {
        using var response = await PostAsync(
            $"/api/reminders/{reminderId}/reopen",
            content: null,
            cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<ReminderSummary>(response, cancellationToken);
    }

    public async Task<ReminderSummary?> UpdateReminderAsync(
        Guid reminderId,
        string title,
        DateTimeOffset dueAtUtc,
        string? note,
        CancellationToken cancellationToken = default)
    {
        using var response = await PutAsJsonAsync(
            $"/api/reminders/{reminderId}",
            new { Title = title, DueAtUtc = dueAtUtc, Note = note },
            cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<ReminderSummary>(response, cancellationToken);
    }

    private async Task<T> GetRequiredAsync<T>(
        string requestUri,
        CancellationToken cancellationToken)
    {
        using var response = await GetAsync(requestUri, cancellationToken);
        await EnsureSuccessAsync(response);
        return await ReadJsonAsync<T>(response, cancellationToken);
    }

    private Task<HttpResponseMessage> GetAsync(string requestUri, CancellationToken cancellationToken) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Get, requestUri), cancellationToken);

    private Task<HttpResponseMessage> DeleteAsync(string requestUri, CancellationToken cancellationToken = default) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Delete, requestUri), cancellationToken);

    private Task<HttpResponseMessage> PostAsync(string requestUri, HttpContent? content, CancellationToken cancellationToken) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Post, requestUri) { Content = content }, cancellationToken);

    private Task<HttpResponseMessage> PostAsJsonAsync<T>(string requestUri, T value, CancellationToken cancellationToken) =>
        PostAsync(requestUri, JsonContent.Create(value, options: JsonOptions), cancellationToken);

    private Task<HttpResponseMessage> PutAsJsonAsync<T>(string requestUri, T value, CancellationToken cancellationToken) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Put, requestUri)
        {
            Content = JsonContent.Create(value, options: JsonOptions)
        }, cancellationToken);

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        {
            var requestPath = request.RequestUri is { IsAbsoluteUri: true } uri
                ? uri.AbsolutePath
                : request.RequestUri?.OriginalString;
            var isLoginRequest = requestPath?.EndsWith("/api/auth/login", StringComparison.OrdinalIgnoreCase) == true;
            if (!isLoginRequest &&
                !string.IsNullOrWhiteSpace(authSession.Token))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authSession.Token);
            }

            return await httpClient.SendAsync(request, cancellationToken);
        }
    }

    private static async Task<T> ReadJsonAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken)
                ?? throw new InvalidOperationException("The CRAB API returned an empty response.");
        }
        catch (System.Text.Json.JsonException exception)
        {
            throw new CrabApiClientException(
                (int)response.StatusCode,
                "The CRAB API returned invalid data.",
                exception);
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = $"The CRAB API returned HTTP {(int)response.StatusCode}.";
        try
        {
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
            var root = problem.RootElement;
            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(detail.GetString()))
            {
                message = detail.GetString()!;
            }
            else if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(title.GetString()))
            {
                message = title.GetString()!;
            }
        }
        catch (JsonException)
        {
            // A non-ProblemDetails response keeps the safe HTTP-status message.
        }

        throw new CrabApiClientException(
            (int)response.StatusCode,
            message);
    }
}

public sealed class CrabApiClientException(
    int statusCode,
    string message,
    Exception? innerException = null) : Exception(message, innerException)
{
    public int StatusCode { get; } = statusCode;
}
