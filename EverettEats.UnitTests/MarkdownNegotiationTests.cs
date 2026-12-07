using EverettEats.Services;
using Microsoft.AspNetCore.Http;
using Xunit;

public class MarkdownNegotiationTests
{
    [Theory]

    // Agents that ask for Markdown.
    [InlineData("text/markdown, text/html, */*", true)] // Claude Code WebFetch
    [InlineData("text/markdown", true)]
    [InlineData("text/markdown;q=0.9, text/html;q=0.8", true)]
    [InlineData("text/html;q=0.5, text/markdown", true)]

    // Browsers, crawlers and curl get HTML.
    [InlineData("text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,*/*;q=0.8", false)]
    [InlineData("*/*", false)]
    [InlineData("text/*", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("text/html, text/markdown;q=0.5", false)]
    [InlineData("text/markdown;q=0", false)]
    [InlineData("not a media type at all ;;;", false)]
    public void PrefersMarkdown_FollowsTheAcceptHeader(string? accept, bool expected)
    {
        Assert.Equal(expected, MarkdownNegotiation.PrefersMarkdown(accept));
    }

    [Theory]
    [InlineData("/", MarkdownNegotiation.PageKind.Index, null)]
    [InlineData("", MarkdownNegotiation.PageKind.Index, null)]
    [InlineData("/recipes", MarkdownNegotiation.PageKind.Index, null)]
    [InlineData("/recipes/", MarkdownNegotiation.PageKind.Index, null)]
    [InlineData("/recipe/ultimate-fudgy-brownies", MarkdownNegotiation.PageKind.Recipe, "ultimate-fudgy-brownies")]
    [InlineData("/recipe/ultimate-fudgy-brownies/", MarkdownNegotiation.PageKind.Recipe, "ultimate-fudgy-brownies")]
    [InlineData("/recipe/ultimate-fudgy-brownies.md", MarkdownNegotiation.PageKind.None, null)]
    [InlineData("/llms.txt", MarkdownNegotiation.PageKind.None, null)]
    [InlineData("/api/recipes", MarkdownNegotiation.PageKind.None, null)]
    [InlineData("/app.css", MarkdownNegotiation.PageKind.None, null)]
    [InlineData("/recipe/a/b", MarkdownNegotiation.PageKind.None, null)]
    public void MatchPage_FindsPagesWithAMarkdownTwin(string path, MarkdownNegotiation.PageKind kind, string? slug)
    {
        var result = MarkdownNegotiation.MatchPage(new PathString(path));

        Assert.Equal(kind, result.Kind);
        Assert.Equal(slug, result.Slug);
    }
}
