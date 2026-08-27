using Crab.Contracts.AI;
using Crab.Web.Preferences;
using Crab.Web.Services;

namespace Crab.Web.Tests;

public sealed class AssistantWorkspaceStateTests
{
    [Fact]
    public void Agent_response_updates_the_server_owned_context_projection_and_preserves_artifacts()
    {
        var state = new AssistantWorkspaceState();
        var context = new CrmContextSnapshot(
            new CrmContextReference("CUS-001", "Nguyễn Văn An"),
            new CrmContextReference("OPP-002", "Life Insurance"),
            null);
        var artifact = new NextBestActionArtifact(
            Guid.NewGuid(),
            "Clarify priorities",
            "Current evidence is incomplete.",
            "Call",
            ["Family protection priorities"],
            null);

        state.AddAgentMessage(
            new ChatResponse(
                Guid.NewGuid(),
                "Grounded answer",
                CrabModelProfile.Economy,
                "gemini-demo",
                ReasoningPreference.Automatic,
                Artifacts: [artifact],
                Context: context));

        Assert.Same(context, state.Context);
        Assert.Equal(artifact, Assert.Single(state.Messages).Artifacts.Single());
    }

    [Fact]
    public void New_conversation_clears_messages_and_context_projection()
    {
        var state = new AssistantWorkspaceState();
        state.AddAgentMessage(
            new ChatResponse(
                Guid.NewGuid(),
                "Grounded answer",
                CrabModelProfile.Economy,
                "gemini-demo",
                ReasoningPreference.Automatic,
                Context: new CrmContextSnapshot(new CrmContextReference("CUS-001", "Nguyễn Văn An"), null, null)));

        state.StartNewConversation(new UserPreferences());

        Assert.Null(state.Context);
        Assert.Empty(state.Messages);
        Assert.Null(state.ConversationId);
    }

    [Fact]
    public void Confirmed_artifact_actions_survive_route_component_recreation_and_clear_with_a_new_conversation()
    {
        var state = new AssistantWorkspaceState();
        var emailArtifactId = Guid.NewGuid();
        var reminderArtifactId = Guid.NewGuid();
        var sentAtUtc = new DateTimeOffset(2030, 1, 1, 2, 0, 0, TimeSpan.Zero);
        var reminderId = Guid.NewGuid();

        state.MarkEmailSent(emailArtifactId, sentAtUtc);
        state.MarkReminderCreated(reminderArtifactId, reminderId);

        Assert.Equal(sentAtUtc, state.GetArtifactActionState(emailArtifactId).EmailSentAtUtc);
        Assert.True(state.GetArtifactActionState(emailArtifactId).IsEmailSent);
        Assert.Equal(reminderId, state.GetArtifactActionState(reminderArtifactId).ReminderId);
        Assert.True(state.GetArtifactActionState(reminderArtifactId).IsReminderCreated);

        state.StartNewConversation(new UserPreferences());

        Assert.False(state.GetArtifactActionState(emailArtifactId).IsEmailSent);
        Assert.False(state.GetArtifactActionState(reminderArtifactId).IsReminderCreated);
    }

    [Fact]
    public void New_conversation_clears_agent_evidence_but_retains_explicit_workspace_selection()
    {
        var state = new AssistantWorkspaceState();
        var customer = new Crab.Contracts.Customers.CustomerDetails(
            "CUS-009",
            "Demo customer",
            "Priority",
            "d***@example.com",
            "***",
            "rm-demo-01",
            [],
            []);
        var evidence = new ChatEvidence(
            [new ChatToolObservation("get_customer", ChatToolKind.McpCrm, true)],
            [],
            new CrmContextSnapshot(new CrmContextReference("CUS-009", "Demo customer"), null, null));

        state.SetWorkspaceCustomer(customer);
        state.AddAgentMessage(new ChatResponse(
            Guid.NewGuid(),
            "Grounded answer",
            CrabModelProfile.Economy,
            "gemini-demo",
            ReasoningPreference.Automatic,
            Evidence: evidence));

        Assert.Same(evidence, Assert.Single(state.Messages).Evidence);

        state.StartNewConversation(new UserPreferences());

        Assert.Equal(new WorkspaceCustomerReference("CUS-009", "Demo customer"), state.WorkspaceCustomer);
        Assert.Empty(state.Messages);
    }

    [Fact]
    public void Workspace_state_notifies_assistant_surfaces_when_customer_selection_or_reset_changes()
    {
        var state = new AssistantWorkspaceState();
        var notifications = 0;
        state.Changed += () => notifications++;

        var customer = new Crab.Contracts.Customers.CustomerDetails(
            "CUS-009",
            "Demo customer",
            "Priority",
            "d***@example.com",
            "***",
            "rm-demo-01",
            [],
            []);
        state.SetWorkspaceCustomer(customer);
        state.StartNewConversation(new UserPreferences());

        Assert.Equal(2, notifications);
        Assert.Equal(new WorkspaceCustomerReference("CUS-009", "Demo customer"), state.WorkspaceCustomer);
    }

    [Fact]
    public void Snapshot_restore_retains_only_the_workspace_customer_reference()
    {
        var state = new AssistantWorkspaceState();
        state.SetWorkspaceCustomer(new Crab.Contracts.Customers.CustomerDetails(
            "CUS-009",
            "Demo customer",
            "Priority",
            "d***@example.com",
            "***",
            "rm-demo-01",
            [],
            []));
        state.SetConversationId(Guid.NewGuid());

        var restored = new AssistantWorkspaceState();
        restored.RestoreSnapshot(state.CaptureSnapshot());

        Assert.Equal(new WorkspaceCustomerReference("CUS-009", "Demo customer"), restored.WorkspaceCustomer);
    }
}
