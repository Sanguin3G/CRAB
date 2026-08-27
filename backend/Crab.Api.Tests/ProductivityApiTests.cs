using System.Net;
using System.Net.Http.Json;
using Crab.Api.AI;
using Crab.Api.Controllers;
using Crab.Api.Integrations.Email;
using Crab.Api.Productivity;
using Crab.Api.Reminders;
using Crab.Contracts.Email;
using Crab.Contracts.Reminders;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crab.Api.Tests;

public sealed class ProductivityApiTests
{
    [Fact]
    public async Task Approved_email_send_delivers_the_exact_RM_edited_fields_and_audits_metadata_only()
    {
        var sender = new RecordingEmailSender();
        var auditStore = new RecordingAuditStore();
        using var factory = CreateFactory(sender, auditStore: auditStore);
        using var client = factory.CreateClient();
        var request = new ApprovedEmailDraftRequest
        {
            ConversationId = Guid.NewGuid(),
            ArtifactId = Guid.NewGuid(),
            To = "rm-reviewed@example.test",
            Subject = "Edited subject",
            Body = "Edited body retained exactly."
        };

        using var response = await client.PostAsJsonAsync("/api/email/send", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new ApprovedEmail(request.To, request.Subject, request.Body), Assert.Single(sender.Messages));
        var audit = Assert.Single(auditStore.Events);
        Assert.Equal("email_send", audit.EventType);
        Assert.Equal("smtp", audit.Provider);
        Assert.Equal("approved_email", audit.ToolName);
        Assert.True(audit.Success);
        Assert.DoesNotContain(request.Subject, audit.ToString());
        Assert.DoesNotContain(request.Body, audit.ToString());
        Assert.DoesNotContain(request.To, audit.ToString());
    }

    [Fact]
    public async Task Approved_email_send_rejects_an_invalid_recipient_without_sending()
    {
        var sender = new RecordingEmailSender();
        using var factory = CreateFactory(sender);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/email/send", new ApprovedEmailDraftRequest
        {
            ConversationId = Guid.NewGuid(),
            ArtifactId = Guid.NewGuid(),
            To = "not-an-email",
            Subject = "Subject",
            Body = "Body"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(sender.Messages);
    }

    [Fact]
    public async Task Repeating_the_same_approved_email_artifact_returns_the_original_result_without_a_second_send()
    {
        var sender = new RecordingEmailSender();
        var auditStore = new RecordingAuditStore();
        using var factory = CreateFactory(sender, auditStore: auditStore);
        using var client = factory.CreateClient();
        var request = new ApprovedEmailDraftRequest
        {
            ConversationId = Guid.NewGuid(),
            ArtifactId = Guid.NewGuid(),
            To = "rm-reviewed@example.test",
            Subject = "Edited subject",
            Body = "Edited body retained exactly."
        };

        using var first = await client.PostAsJsonAsync("/api/email/send", request);
        using var second = await client.PostAsJsonAsync("/api/email/send", request);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Single(sender.Messages);
        Assert.Single(auditStore.Events);
    }

    [Fact]
    public async Task Approved_email_send_reports_a_safe_failure_without_sending_a_second_message()
    {
        var sender = new RecordingEmailSender { Failure = new EmailDeliveryException("SMTP password leaked nowhere") };
        var auditStore = new RecordingAuditStore();
        using var factory = CreateFactory(sender, auditStore: auditStore);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/email/send", new ApprovedEmailDraftRequest
        {
            ConversationId = Guid.NewGuid(),
            ArtifactId = Guid.NewGuid(),
            To = "rm-reviewed@example.test",
            Subject = "Subject",
            Body = "Body"
        });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Empty(sender.Messages);
        var audit = Assert.Single(auditStore.Events);
        Assert.False(audit.Success);
        Assert.Equal(nameof(EmailDeliveryException), audit.ErrorType);
    }

    [Fact]
    public async Task Explicit_reminder_create_delegates_a_confirmed_proposal_without_an_agent_side_effect()
    {
        var reminders = new RecordingReminderService();
        using var factory = CreateFactory(reminderService: reminders);
        using var client = factory.CreateClient();
        var dueAtUtc = new DateTimeOffset(2030, 1, 2, 2, 0, 0, TimeSpan.Zero);

        using var response = await client.PostAsJsonAsync("/api/reminders", new CreateReminderRequest
        {
            ConversationId = Guid.NewGuid(),
            ArtifactId = Guid.NewGuid(),
            Title = "Call Nguyá»…n VÄƒn An",
            DueAtUtc = dueAtUtc,
            Note = "Discuss protection priorities."
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var command = Assert.Single(reminders.Created);
        Assert.Equal(dueAtUtc, command.DueAtUtc);
        Assert.Equal("Call Nguyá»…n VÄƒn An", command.Title);
    }

    [Fact]
    public async Task Reminder_list_and_reopen_use_the_management_endpoints()
    {
        var reminderId = Guid.NewGuid();
        var reminder = new ReminderSummary(
            reminderId,
            "rm-demo-01",
            "CUS-001",
            "OPP-002",
            null,
            "Protection follow-up",
            "Confirm current coverage.",
            new DateTimeOffset(2030, 1, 2, 2, 0, 0, TimeSpan.Zero),
            ReminderStatus.Completed,
            new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2030, 1, 2, 1, 0, 0, TimeSpan.Zero));
        var reminders = new RecordingReminderService { Reminders = [reminder] };
        using var factory = CreateFactory(reminderService: reminders);
        using var client = factory.CreateClient();

        using var listResponse = await client.GetAsync("/api/reminders");
        using var reopenResponse = await client.PostAsync($"/api/reminders/{reminderId}/reopen", content: null);

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, reopenResponse.StatusCode);
        var listed = await listResponse.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal(1, listed.GetArrayLength());
        Assert.Equal(reminderId, Assert.Single(reminders.Reopened));
    }

    [Fact]
    public async Task Reminder_update_validates_and_delegates_editable_fields_only()
    {
        var reminderId = Guid.NewGuid();
        var updated = new ReminderSummary(
            reminderId,
            "rm-demo-01",
            "CUS-001",
            "OPP-002",
            null,
            "Updated follow-up",
            "Updated note",
            new DateTimeOffset(2030, 1, 3, 2, 0, 0, TimeSpan.Zero),
            ReminderStatus.Active,
            new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
            null);
        var reminders = new RecordingReminderService { UpdateResult = updated };
        using var factory = CreateFactory(reminderService: reminders);
        using var client = factory.CreateClient();

        using var response = await client.PutAsJsonAsync($"/api/reminders/{reminderId}", new RemindersController.UpdateReminderRequest
        {
            Title = "Updated follow-up",
            DueAtUtc = updated.DueAtUtc,
            Note = "Updated note"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var command = Assert.Single(reminders.Updated).Command;
        Assert.Equal("Updated follow-up", command.Title);
        Assert.Equal(updated.DueAtUtc, command.DueAtUtc);
        Assert.Equal("Updated note", command.Note);
    }

    private static WebApplicationFactory<Program> CreateFactory(
        RecordingEmailSender? emailSender = null,
        RecordingReminderService? reminderService = null,
        RecordingAuditStore? auditStore = null,
        RecordingEmailActionStore? emailActionStore = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                if (emailSender is not null)
                {
                    services.RemoveAll<IEmailSender>();
                    services.AddSingleton<IEmailSender>(emailSender);
                }

                services.RemoveAll<IApprovedEmailActionStore>();
                services.AddSingleton<IApprovedEmailActionStore>(emailActionStore ?? new RecordingEmailActionStore());

                if (reminderService is not null)
                {
                    services.RemoveAll<IReminderService>();
                    services.AddSingleton<IReminderService>(reminderService);
                }

                if (auditStore is not null)
                {
                    services.RemoveAll<IAiAuditStore>();
                    services.AddSingleton<IAiAuditStore>(auditStore);
                }
            }));

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<ApprovedEmail> Messages { get; } = [];

        public Exception? Failure { get; init; }

        public Task SendAsync(ApprovedEmail email, CancellationToken cancellationToken = default)
        {
            if (Failure is not null)
            {
                return Task.FromException(Failure);
            }

            Messages.Add(email);
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingReminderService : IReminderService
    {
        public List<ReminderCreateCommand> Created { get; } = [];

        public IReadOnlyList<ReminderSummary> Reminders { get; init; } = [];

        public List<Guid> Reopened { get; } = [];

        public List<(Guid ReminderId, ReminderUpdateCommand Command)> Updated { get; } = [];

        public ReminderSummary? UpdateResult { get; init; }

        public Task<ReminderSummary> CreateAsync(ReminderCreateCommand command, CancellationToken cancellationToken = default)
        {
            Created.Add(command);
            return Task.FromResult(
                new ReminderSummary(
                    Guid.NewGuid(),
                    "rm-demo-01",
                    command.CustomerId,
                    command.OpportunityId,
                    command.CampaignId,
                    command.Title,
                    command.Note,
                    command.DueAtUtc,
                    ReminderStatus.Active,
                    new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
                    null));
        }

        public Task<IReadOnlyList<ReminderSummary>> ListActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReminderSummary>>([]);

        public Task<IReadOnlyList<ReminderSummary>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Reminders);

        public Task<ReminderSummary?> CompleteAsync(Guid reminderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<ReminderSummary?>(null);

        public Task<ReminderSummary?> ReopenAsync(Guid reminderId, CancellationToken cancellationToken = default)
        {
            Reopened.Add(reminderId);
            return Task.FromResult(Reminders.SingleOrDefault(item => item.Id == reminderId));
        }

        public Task<ReminderSummary?> UpdateAsync(Guid reminderId, ReminderUpdateCommand command, CancellationToken cancellationToken = default)
        {
            Updated.Add((reminderId, command));
            return Task.FromResult(UpdateResult);
        }
    }

    private sealed class RecordingEmailActionStore : IApprovedEmailActionStore
    {
        private readonly Dictionary<(Guid ConversationId, Guid ArtifactId), (Guid ActionId, DateTimeOffset? SentAtUtc, bool IsSending)> actions = [];

        public Task<ApprovedEmailActionClaim> BeginAsync(
            Guid conversationId,
            Guid artifactId,
            string? customerId,
            CancellationToken cancellationToken = default)
        {
            var key = (conversationId, artifactId);
            if (actions.TryGetValue(key, out var existing))
            {
                if (existing.SentAtUtc is not null)
                {
                    return Task.FromResult(new ApprovedEmailActionClaim(existing.ActionId, existing.SentAtUtc));
                }

                if (existing.IsSending)
                {
                    return Task.FromException<ApprovedEmailActionClaim>(
                        new ApprovedEmailActionInProgressException("The email is already being sent."));
                }
            }

            var actionId = existing.ActionId == Guid.Empty ? Guid.NewGuid() : existing.ActionId;
            actions[key] = (actionId, null, true);
            return Task.FromResult(new ApprovedEmailActionClaim(actionId, null));
        }

        public Task MarkSentAsync(Guid actionId, DateTimeOffset sentAtUtc, CancellationToken cancellationToken = default)
        {
            var key = actions.Single(item => item.Value.ActionId == actionId).Key;
            actions[key] = (actionId, sentAtUtc, false);
            return Task.CompletedTask;
        }

        public Task MarkFailedAsync(Guid actionId, CancellationToken cancellationToken = default)
        {
            var key = actions.Single(item => item.Value.ActionId == actionId).Key;
            actions[key] = (actionId, null, false);
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingAuditStore : IAiAuditStore
    {
        public List<AiAuditEvent> Events { get; } = [];

        public Task RecordAsync(AiAuditEvent auditEvent, CancellationToken cancellationToken = default)
        {
            Events.Add(auditEvent);
            return Task.CompletedTask;
        }
    }
}
