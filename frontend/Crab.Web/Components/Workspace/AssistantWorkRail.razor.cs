using Crab.Contracts.AI;
using Crab.Contracts.Reminders;
using Crab.Web.Services;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Workspace;

public partial class AssistantWorkRail
{
    [Parameter]
    public bool IsCollapsed { get; set; }

    [Parameter]
    public IReadOnlyList<AssistantMessage> Messages { get; set; } = [];

    [Parameter]
    public IReadOnlyList<ReminderSummary> ActiveReminders { get; set; } = [];

    [Parameter]
    public IReadOnlyDictionary<string, string> CustomerNames { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    [Parameter]
    public bool IsLoadingReminders { get; set; }

    [Parameter]
    public Guid? CompletingReminderId { get; set; }

    [Parameter]
    public Guid? PendingCompletionId { get; set; }

    [Parameter]
    public EventCallback<ReminderSummary> OnOpenReminder { get; set; }

    [Parameter]
    public EventCallback<Guid> OnRequestComplete { get; set; }

    [Parameter]
    public EventCallback<Guid> OnConfirmComplete { get; set; }

    [Parameter]
    public EventCallback OnCancelComplete { get; set; }

    [Parameter]
    public EventCallback<Guid> OnOpenArtifact { get; set; }

    [Parameter]
    public EventCallback<Guid> OnOpenEvidence { get; set; }

    [Parameter]
    public EventCallback<bool> OnCollapsedChanged { get; set; }

    private RailTab selectedTab = RailTab.Work;
    private bool manuallySelectedTab;

    private IReadOnlyList<WorkRailItem> WorkItems =>
        Messages
            .Where(item => !item.IsUser)
            .SelectMany(item => item.Artifacts.Select(artifact => new WorkRailItem(artifact, ArtifactLabel(artifact), ArtifactStatus(artifact))))
            .Reverse()
            .Take(6)
            .ToArray();

    private int WorkCount => WorkItems.Count;

    private int FollowUpAttentionCount => ActiveReminders.Count(item => item.DueAtUtc <= DateTimeOffset.UtcNow);

    private AssistantMessage? LatestEvidence => Messages
        .Where(item => !item.IsUser && (item.Evidence is not null || item.Sources.Count > 0))
        .LastOrDefault();

    private int EvidenceCount => LatestEvidence is null ? 0 : 1;

    private IReadOnlyList<ReminderSummary> VisibleFollowUps => ActiveReminders
        .OrderByDescending(item => item.DueAtUtc <= DateTimeOffset.UtcNow)
        .ThenBy(item => item.DueAtUtc)
        .Take(5)
        .ToArray();

    protected override void OnParametersSet()
    {
        if (manuallySelectedTab)
        {
            return;
        }

        selectedTab = WorkCount > 0
            ? RailTab.Work
            : FollowUpAttentionCount > 0
                ? RailTab.FollowUps
                : EvidenceCount > 0
                    ? RailTab.Evidence
                    : RailTab.Work;
    }

    private void SelectTab(RailTab tab)
    {
        selectedTab = tab;
        manuallySelectedTab = true;
    }

    private Task CollapseRail() => OnCollapsedChanged.InvokeAsync(true);

    private string CustomerName(ReminderSummary reminder) =>
        !string.IsNullOrWhiteSpace(reminder.CustomerId) && CustomerNames.TryGetValue(reminder.CustomerId, out var name)
            ? name
            : reminder.CustomerId ?? "Customer context unavailable";

    private static string RelativeTime(ReminderSummary reminder)
    {
        var delta = reminder.DueAtUtc - DateTimeOffset.UtcNow;
        if (delta <= TimeSpan.Zero)
        {
            var overdue = DateTimeOffset.UtcNow - reminder.DueAtUtc;
            return overdue.TotalHours >= 1 ? $"{overdue.Hours + (overdue.Days * 24)}h overdue" : $"{Math.Max(1, overdue.Minutes)}m overdue";
        }

        return delta.TotalHours < 24 ? $"Due in {Math.Max(1, delta.Minutes)}m" : $"{reminder.DueAtUtc.ToLocalTime():dd MMM - HH:mm}";
    }

    private static string RelativeTimeClass(ReminderSummary reminder) =>
        reminder.DueAtUtc <= DateTimeOffset.UtcNow ? "is-overdue" : "";

    private static string ArtifactLabel(ChatArtifact artifact) => artifact switch
    {
        NextBestActionArtifact => "Next Best Action",
        EmailDraftArtifact => "Email draft",
        CallScriptArtifact => "Call script",
        ReminderProposalArtifact => "Reminder proposal",
        _ => "Work product"
    };

    private string ArtifactStatus(ChatArtifact artifact) => artifact switch
    {
        EmailDraftArtifact email when AssistantState.GetArtifactActionState(email.Id).IsEmailSent => "Sent",
        EmailDraftArtifact => "Awaiting approval",
        ReminderProposalArtifact reminder when AssistantState.GetArtifactActionState(reminder.Id).IsReminderCreated => "Created",
        ReminderProposalArtifact => "Awaiting confirmation",
        _ => "Ready"
    };

    [Inject]
    private AssistantWorkspaceState AssistantState { get; set; } = null!;

    private sealed record WorkRailItem(ChatArtifact Artifact, string Label, string Status);

    private enum RailTab
    {
        Work,
        FollowUps,
        Evidence
    }
}
