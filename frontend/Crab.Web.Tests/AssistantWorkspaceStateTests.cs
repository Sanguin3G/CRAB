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
}
