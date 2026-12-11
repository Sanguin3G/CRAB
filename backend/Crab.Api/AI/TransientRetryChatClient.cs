using Google.GenAI;
using Microsoft.Extensions.AI;

namespace Crab.Api.AI;

/// <summary>
/// Retries a single model call when Gemini reports a transient overload (5xx or 429).
/// Sits inside function invocation, so a retry never repeats a tool call.
/// </summary>
public sealed class TransientRetryChatClient(IChatClient inner, ILogger logger, int maxAttempts = 3, TimeSpan? baseDelay = null)
    : DelegatingChatClient(inner)
{
    private readonly TimeSpan delay = baseDelay ?? TimeSpan.FromMilliseconds(800);

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var history = messages as IReadOnlyCollection<ChatMessage> ?? messages.ToList();
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await base.GetResponseAsync(history, options, cancellationToken);
            }
            catch (ApiException exception) when (attempt < maxAttempts && IsTransient(exception))
            {
                var wait = delay * Math.Pow(2, attempt - 1);
                logger.LogWarning(
                    "Gemini returned a transient {StatusCode}; retrying in {DelayMs} ms (attempt {Attempt}/{MaxAttempts}).",
                    exception.StatusCode,
                    wait.TotalMilliseconds,
                    attempt + 1,
                    maxAttempts);
                await Task.Delay(wait, cancellationToken);
            }
        }
    }

    internal static bool IsTransient(ApiException exception) =>
        exception is ServerError || exception.StatusCode == 429;
}
