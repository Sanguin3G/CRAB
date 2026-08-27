using System.ComponentModel.DataAnnotations;
using Crab.Contracts.AI;
using Crab.Contracts.Email;
using Crab.Contracts.Reminders;
using Crab.Web.ApiClients;
using Crab.Web.Services;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Workspace;

public partial class AssistantWorkArtifact
{
    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    [Inject]
    private AssistantWorkspaceState AssistantState { get; set; } = null!;

    [Parameter, EditorRequired]
    public ChatArtifact Artifact { get; set; } = null!;

    [Parameter, EditorRequired]
    public Guid ConversationId { get; set; }

    [Parameter]
    public EventCallback<string> OnPromptRequested { get; set; }

    [Parameter]
    public EventCallback<ArtifactCopyRequest> OnCopyRequested { get; set; }

    [Parameter]
    public Guid? CopiedArtifactId { get; set; }

    private EmailDraftForm emailForm = new();
    private Guid? initializedEmailArtifactId;
    private bool isSendingEmail;
    private string? emailError;
    private bool isCreatingReminder;
    private string? reminderError;

    private bool IsCopied => CopiedArtifactId == Artifact.Id;

    protected override void OnParametersSet()
    {
        if (Artifact is EmailDraftArtifact emailDraft && initializedEmailArtifactId != emailDraft.Id)
        {
            initializedEmailArtifactId = emailDraft.Id;
            emailForm = new EmailDraftForm
            {
                To = emailDraft.To,
                Subject = emailDraft.Subject,
                Body = emailDraft.Body
            };
            emailError = null;
        }
    }

    private async Task SendEmailAsync()
    {
        if (Artifact is not EmailDraftArtifact || isSendingEmail || AssistantState.GetArtifactActionState(Artifact.Id).IsEmailSent)
        {
            return;
        }

        isSendingEmail = true;
        emailError = null;
        try
        {
            var result = await CrabApiClient.SendApprovedEmailAsync(
                new ApprovedEmailDraftRequest
                {
                    ConversationId = ConversationId,
                    ArtifactId = Artifact.Id,
                    To = emailForm.To.Trim(),
                    Subject = emailForm.Subject,
                    Body = emailForm.Body
                });
            AssistantState.MarkEmailSent(Artifact.Id, result.SentAtUtc);
        }
        catch (CrabApiClientException)
        {
            emailError = "Email could not be sent. Review the draft and SMTP availability, then retry.";
        }
        finally
        {
            isSendingEmail = false;
        }
    }

    private async Task CreateReminderAsync()
    {
        if (Artifact is not ReminderProposalArtifact reminder || isCreatingReminder || AssistantState.GetArtifactActionState(Artifact.Id).IsReminderCreated)
        {
            return;
        }

        isCreatingReminder = true;
        reminderError = null;
        try
        {
            var createdReminder = await CrabApiClient.CreateReminderAsync(
                new CreateReminderRequest
                {
                    ConversationId = ConversationId,
                    ArtifactId = reminder.Id,
                    Title = reminder.Title,
                    DueAtUtc = reminder.DueAtUtc,
                    Note = reminder.Note
                });
            AssistantState.MarkReminderCreated(reminder.Id, createdReminder.Id);
        }
        catch (CrabApiClientException)
        {
            reminderError = "Reminder could not be created. Review the proposed time and try again.";
        }
        finally
        {
            isCreatingReminder = false;
        }
    }

    private Task RequestCallScriptAsync() =>
        OnPromptRequested.InvokeAsync("Prepare a structured call script for this Next Best Action.");

    private Task RequestEmailDraftAsync() =>
        OnPromptRequested.InvokeAsync("Prepare an editable follow-up email draft for this Next Best Action.");

    private Task RequestReminderAsync() =>
        OnPromptRequested.InvokeAsync("Propose a follow-up reminder for this Next Best Action.");

    private Task RequestCallScriptReminderAsync() =>
        OnPromptRequested.InvokeAsync("Propose a follow-up reminder based on the call script above.");

    private Task CopyArtifactAsync(string text) =>
        OnCopyRequested.InvokeAsync(new ArtifactCopyRequest(Artifact.Id, text));

    private static string CopyText(NextBestActionArtifact artifact) =>
        $"{artifact.Title}{Environment.NewLine}{Environment.NewLine}{artifact.Rationale}" +
        (string.IsNullOrWhiteSpace(artifact.EvidenceSummary) ? string.Empty : $"{Environment.NewLine}{Environment.NewLine}Grounding: {artifact.EvidenceSummary}") +
        (string.IsNullOrWhiteSpace(artifact.SuggestedChannel) ? string.Empty : $"{Environment.NewLine}Suggested channel: {artifact.SuggestedChannel}");

    private string CopyText(EmailDraftArtifact artifact) =>
        $"To: {emailForm.To}{Environment.NewLine}Subject: {emailForm.Subject}{Environment.NewLine}{Environment.NewLine}{emailForm.Body}";

    private static string CopyText(CallScriptArtifact artifact) =>
        $"Objective{Environment.NewLine}{artifact.Objective}{Environment.NewLine}{Environment.NewLine}" +
        $"Opening{Environment.NewLine}{artifact.Opening}{Environment.NewLine}{Environment.NewLine}" +
        $"Key questions{Environment.NewLine}{string.Join(Environment.NewLine, artifact.KeyQuestions.Select(item => $"- {item}"))}{Environment.NewLine}{Environment.NewLine}" +
        $"Talking points{Environment.NewLine}{string.Join(Environment.NewLine, artifact.TalkingPoints.Select(item => $"- {item}"))}{Environment.NewLine}{Environment.NewLine}" +
        $"Guardrails{Environment.NewLine}{string.Join(Environment.NewLine, artifact.Guardrails.Select(item => $"- {item}"))}{Environment.NewLine}{Environment.NewLine}" +
        $"Closing{Environment.NewLine}{artifact.Closing}";

    private static string CopyText(ReminderProposalArtifact artifact) =>
        $"{artifact.Title}{Environment.NewLine}Due: {artifact.DueAtUtc.ToLocalTime():dddd, dd MMMM yyyy · HH:mm}" +
        (string.IsNullOrWhiteSpace(artifact.Note) ? string.Empty : $"{Environment.NewLine}{Environment.NewLine}{artifact.Note}");

    private sealed class EmailDraftForm
    {
        [Required, EmailAddress, StringLength(320)]
        public string To { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required, StringLength(10000)]
        public string Body { get; set; } = string.Empty;
    }
}

public sealed record ArtifactCopyRequest(Guid ArtifactId, string Text);
