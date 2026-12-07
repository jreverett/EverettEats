using System.Text.RegularExpressions;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace EverettEats.Services
{
    /// <summary>
    /// Decides when a page request should get Markdown instead of HTML. Agents such
    /// as Claude Code, OpenCode and Copilot CLI send an Accept header listing
    /// text/markdown; browsers never do, so people always get the normal page.
    /// </summary>
    public static partial class MarkdownNegotiation
    {
        public enum PageKind
        {
            None,
            Index,
            Recipe,
        }

        // True when the Accept header names text/markdown and rates it at least as
        // highly as text/html. Ties go to Markdown: an agent that bothered to list
        // it wants it (Claude Code sends "text/markdown, text/html, */*").
        // Wildcards never count, so "*/*" alone (curl, crawlers) still gets HTML.
        public static bool PrefersMarkdown(StringValues accept)
        {
            if (StringValues.IsNullOrEmpty(accept)
                || !MediaTypeHeaderValue.TryParseList(accept, out var mediaTypes))
            {
                return false;
            }

            double? markdown = null;
            double html = 0;
            foreach (var mediaType in mediaTypes)
            {
                var quality = mediaType.Quality ?? 1;
                if (mediaType.MediaType.Equals("text/markdown", StringComparison.OrdinalIgnoreCase))
                {
                    markdown = Math.Max(markdown ?? 0, quality);
                }
                else if (mediaType.MediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase))
                {
                    html = Math.Max(html, quality);
                }
            }

            return markdown > 0 && markdown >= html;
        }

        // Matches the pages that have a Markdown twin: the home page and recipe list
        // (both answered with the llms.txt index) and each /recipe/{slug} page.
        public static (PageKind Kind, string? Slug) MatchPage(PathString path)
        {
            var value = path.Value ?? string.Empty;
            if (value is "" or "/")
            {
                return (PageKind.Index, null);
            }

            if (value.TrimEnd('/').Equals("/recipes", StringComparison.OrdinalIgnoreCase))
            {
                return (PageKind.Index, null);
            }

            var match = RecipePathRegex().Match(value);
            return match.Success ? (PageKind.Recipe, match.Groups["slug"].Value) : (PageKind.None, null);
        }

        [GeneratedRegex(@"^/recipe/(?<slug>[A-Za-z0-9-]+)/?$")]
        private static partial Regex RecipePathRegex();
    }
}
