namespace Crab.Web.Components.Workspace;

/// <summary>
/// Keeps browser speech interim text separate from the editable composer draft.
/// Interim updates replace one another; only the final result is committed.
/// </summary>
public sealed class BrowserSpeechTranscriptState
{
    private bool committed;

    public string InterimText { get; private set; } = string.Empty;

    public void Reset()
    {
        InterimText = string.Empty;
        committed = false;
    }

    public void SetInterim(string? text)
    {
        if (!committed)
        {
            InterimText = text?.Trim() ?? string.Empty;
        }
    }

    public string Commit(string? text)
    {
        if (committed)
        {
            return string.Empty;
        }

        committed = true;
        InterimText = string.Empty;
        return text?.Trim() ?? string.Empty;
    }

    public void Abort()
    {
        committed = true;
        InterimText = string.Empty;
    }
}
