using Markdig;
using Microsoft.AspNetCore.Components;
using System.Net;
using System.Text.RegularExpressions;

namespace Crab.Web.Components.Workspace;

public partial class AssistantMarkdown
{
    private static readonly MarkdownPipeline pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .UsePipeTables()
        .UseEmphasisExtras()
        .Build();

    private static readonly Regex anchorPattern = new(
        "<a href=\"(?<href>[^\"]*)\"(?<suffix>[^>]*)>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    [Parameter]
    [EditorRequired]
    public string Text { get; set; } = string.Empty;

    private static class AssistantMarkdownRenderer
    {
        public static string ToHtml(string? markdown) =>
            string.IsNullOrWhiteSpace(markdown)
                ? string.Empty
                : RewriteUnsafeLinks(Markdown.ToHtml(markdown, pipeline));

        private static string RewriteUnsafeLinks(string html) =>
            anchorPattern.Replace(html, match =>
            {
                var href = WebUtility.HtmlDecode(match.Groups["href"].Value);
                return IsSafeHref(href)
                    ? match.Value
                    : $"<a{match.Groups["suffix"].Value}>";
            });

        private static bool IsSafeHref(string href) =>
            Uri.TryCreate(href, UriKind.Absolute, out var uri)
            && (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                || uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                || uri.Scheme.Equals(Uri.UriSchemeMailto, StringComparison.OrdinalIgnoreCase));
    }
}
