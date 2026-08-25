using Crab.Web.Components.Workspace;

namespace Crab.Web.Tests;

public sealed class AssistantComposerStateTests
{
    [Fact]
    public void Empty_idle_composer_is_neutrally_disabled()
    {
        var composer = new AssistantComposerState();

        Assert.Equal(AssistantSendLifecycle.Idle, composer.Lifecycle);
        Assert.False(composer.IsBusy);
        Assert.True(composer.IsSendDisabled);
        Assert.False(composer.CanSend);
        Assert.Equal("Send", composer.SendButtonLabel);
    }

    [Fact]
    public void Valid_idle_draft_enables_send_with_normal_semantics()
    {
        var composer = new AssistantComposerState { Message = "Cho tôi xem Nguyễn Văn An." };

        Assert.True(composer.CanSend);
        Assert.False(composer.IsSendDisabled);
        Assert.False(composer.IsInputDisabled);
        Assert.Equal("Send message to CRAB Assistant", composer.SendButtonAriaLabel);
    }

    [Fact]
    public void Processing_state_disables_composer_and_uses_busy_semantics()
    {
        var composer = new AssistantComposerState { Message = "Cơ hội bảo hiểm đó phù hợp không?" };

        Assert.True(composer.TryBeginSend(out var message));

        Assert.Equal("Cơ hội bảo hiểm đó phù hợp không?", message);
        Assert.Equal(AssistantSendLifecycle.Processing, composer.Lifecycle);
        Assert.True(composer.IsBusy);
        Assert.True(composer.IsInputDisabled);
        Assert.True(composer.IsSendDisabled);
        Assert.False(composer.CanSend);
        Assert.Equal("Working…", composer.SendButtonLabel);
        Assert.Equal("CRAB Assistant is processing", composer.SendButtonAriaLabel);
    }

    [Fact]
    public void Completion_immediately_restores_idle_state()
    {
        var composer = new AssistantComposerState { Message = "Xin chào" };
        Assert.True(composer.TryBeginSend(out _));

        composer.CompleteSend();

        Assert.Equal(AssistantSendLifecycle.Idle, composer.Lifecycle);
        Assert.False(composer.IsBusy);
        Assert.False(composer.IsInputDisabled);
        Assert.True(composer.IsSendDisabled);
        Assert.Equal("Send", composer.SendButtonLabel);
    }

    [Fact]
    public void Send_cannot_start_twice_while_processing()
    {
        var composer = new AssistantComposerState { Message = "Xin chào" };
        Assert.True(composer.TryBeginSend(out _));

        Assert.False(composer.TryBeginSend(out var secondMessage));
        Assert.Equal(string.Empty, secondMessage);
    }

    [Fact]
    public void Retry_uses_the_last_failed_message_without_requiring_a_draft()
    {
        var composer = new AssistantComposerState();

        Assert.True(composer.TryBeginRetry("Cho toi xem Nguyen Van An.", out var retryMessage));
        Assert.Equal("Cho toi xem Nguyen Van An.", retryMessage);
        Assert.True(composer.IsBusy);
        Assert.True(composer.IsSendDisabled);
    }
}
