namespace Crab.Web.Components.Workspace;

/// <summary>
/// Owns the single send lifecycle for an assistant composer. All interactive
/// and visual states are derived from this object to keep them in sync.
/// </summary>
internal sealed class AssistantComposerState
{
    public string Message { get; set; } = string.Empty;

    public void AppendText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        Message = string.IsNullOrWhiteSpace(Message) ? text.Trim() : $"{Message.Trim()} {text.Trim()}";
    }

    public AssistantSendLifecycle Lifecycle { get; private set; } = AssistantSendLifecycle.Idle;

    public bool IsBusy => Lifecycle == AssistantSendLifecycle.Processing;

    public bool CanSend => !IsBusy && !string.IsNullOrWhiteSpace(Message);

    public bool IsInputDisabled => IsBusy;

    public bool IsSendDisabled => !CanSend;

    public string SendButtonLabel => IsBusy ? "Working…" : "Send";

    public string SendButtonAriaLabel => IsBusy
        ? "CRAB Assistant is processing"
        : "Send message to CRAB Assistant";

    public bool TryBeginSend(out string message)
    {
        message = Message.Trim();

        if (!CanSend)
        {
            return false;
        }

        Message = string.Empty;
        Lifecycle = AssistantSendLifecycle.Processing;
        return true;
    }

    public bool TryBeginRetry(string? retryMessage, out string message)
    {
        message = retryMessage?.Trim() ?? string.Empty;

        if (IsBusy || string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        Lifecycle = AssistantSendLifecycle.Processing;
        return true;
    }

    public void CompleteSend() => Lifecycle = AssistantSendLifecycle.Idle;
}

internal enum AssistantSendLifecycle
{
    Idle,
    Processing
}
