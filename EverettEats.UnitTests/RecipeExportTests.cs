using System.Text.Json;
using System.Xml.Linq;
using EverettEats.Models;
using EverettEats.Services;
using Xunit;

public class RecipeExportTests
{
    private const string BaseUrl = "https://example.test/";

    [Theory]
    [InlineData("15 minutes", "PT15M")]
    [InlineData("25-30 minutes", "PT25M")]
    [InlineData("1 hour", "PT1H")]
    [InlineData("1 hour 30 minutes", "PT1H30M")]
    [InlineData("2 hours 20 minutes", "PT2H20M")]
    [InlineData("4-5 hours", "PT4H")]
    [InlineData("3 hours 30 minutes (includes cooling)", "PT3H30M")]
    [InlineData("1.5 hours", "PT1H30M")]
    [InlineData("10 mins", "PT10M")]
    [InlineData("overnight", null)]
    [InlineData("", null)]
    public void ToIsoDuration_ParsesFreeTextTimes(string text, string? expected)
    {
        Assert.Equal(expected, RecipeExport.ToIsoDuration(text));
    }

    [Fact]
    public void ToJsonLd_ProducesSchemaOrgRecipe()
    {
        var json = RecipeExport.ToJsonLd(SampleRecipe(), BaseUrl);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal("https://schema.org", root.GetProperty("@context").GetString());
        Assert.Equal("Recipe", root.GetProperty("@type").GetString());
        Assert.Equal("Test Brownies", root.GetProperty("name").GetString());
        Assert.Equal("https://example.test/recipe/test-brownies", root.GetProperty("url").GetString());
        Assert.Equal("https://example.test/images/brownies.jpeg", root.GetProperty("image")[0].GetString());
        Assert.Equal("PT15M", root.GetProperty("prepTime").GetString());
        Assert.Equal("PT25M", root.GetProperty("cookTime").GetString());
        Assert.Equal("Main Dishes", root.GetProperty("recipeCategory").GetString());
        Assert.Equal("16 brownies", root.GetProperty("recipeYield").GetString());
        Assert.Equal(2, root.GetProperty("recipeIngredient").GetArrayLength());
        Assert.Equal("HowToStep", root.GetProperty("recipeInstructions")[0].GetProperty("@type").GetString());
        Assert.Equal("8x8 tin", root.GetProperty("tool")[0].GetProperty("name").GetString());
    }

    [Fact]
    public void ToJsonLd_CannotBreakOutOfScriptTag()
    {
        var recipe = SampleRecipe();
        recipe.Description = "</script><script>alert(1)</script>";

        var json = RecipeExport.ToJsonLd(recipe, BaseUrl);

        Assert.DoesNotContain("<", json);
        Assert.DoesNotContain(">", json);
    }

    [Fact]
    public void ToMarkdown_IncludesEverySection()
    {
        var markdown = RecipeExport.ToMarkdown(SampleRecipe(), BaseUrl);

        Assert.StartsWith("# Test Brownies", markdown);
        Assert.Contains("- **Category:** Main Dishes", markdown);
        Assert.Contains("- **Difficulty:** Medium", markdown);
        Assert.Contains("- **Cool/chill time:** 1 hour", markdown);
        Assert.Contains("## Ingredients\n\n- 225g butter\n- 2 eggs", markdown.Replace("\r\n", "\n"));
        Assert.Contains("## Equipment", markdown);
        Assert.Contains("1. Melt the butter.", markdown);
        Assert.Contains("2. Bake.", markdown);
        Assert.Contains("## Tips\n\n- Don't overmix.", markdown.Replace("\r\n", "\n"));
    }

    [Fact]
    public void ToMarkdown_SkipsEmptySections()
    {
        var recipe = SampleRecipe();
        recipe.Equipment = [];
        recipe.Tips = [];
        recipe.CoolTime = string.Empty;

        var markdown = RecipeExport.ToMarkdown(recipe, BaseUrl);

        Assert.DoesNotContain("## Equipment", markdown);
        Assert.DoesNotContain("## Tips", markdown);
        Assert.DoesNotContain("Cool/chill", markdown);
    }

    [Fact]
    public void ToLlmsTxt_ListsRecipesByCategoryWithMarkdownLinks()
    {
        var llms = RecipeExport.ToLlmsTxt([SampleRecipe()], BaseUrl);

        Assert.StartsWith("# Everett's Recipe Notebook", llms);
        Assert.Contains("https://example.test/llms-full.txt", llms);
        Assert.Contains("https://example.test/api/recipes", llms);
        Assert.Contains("## Main Dishes", llms);
        Assert.Contains("- [Test Brownies](https://example.test/recipe/test-brownies.md): Fudgy.", llms);
    }

    [Fact]
    public void ToLlmsFullTxt_NestsEachRecipeUnderOneTitle()
    {
        var full = RecipeExport.ToLlmsFullTxt([SampleRecipe()], BaseUrl).Replace("\r\n", "\n");

        Assert.Single(full.Split('\n'), line => line.StartsWith("# ", StringComparison.Ordinal));
        Assert.Contains("\n## Test Brownies\n", full);
        Assert.Contains("\n### Ingredients\n", full);
    }

    [Fact]
    public void ToApiModel_UsesWordsAndAbsoluteUrls()
    {
        var model = RecipeExport.ToApiModel(SampleRecipe(), BaseUrl);

        Assert.Equal("Main Dishes", model.Category);
        Assert.Equal("Medium", model.Difficulty);
        Assert.Equal("https://example.test/recipe/test-brownies", model.Url);
        Assert.Equal("https://example.test/recipe/test-brownies.md", model.MarkdownUrl);
        Assert.Equal("https://example.test/images/brownies.jpeg", model.Images[0]);
        Assert.Equal("2025-05-17", model.DateAdded);
    }

    [Fact]
    public void ToSitemapXml_IsValidAndListsEveryRecipe()
    {
        var xml = XDocument.Parse(RecipeExport.ToSitemapXml([SampleRecipe()], BaseUrl));
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var locations = xml.Descendants(ns + "loc").Select(e => e.Value).ToList();

        Assert.Contains("https://example.test/", locations);
        Assert.Contains("https://example.test/recipes", locations);
        Assert.Contains("https://example.test/recipe/test-brownies", locations);
    }

    [Fact]
    public void ToRobotsTxt_AllowsEveryoneAndPointsToSitemap()
    {
        var robots = RecipeExport.ToRobotsTxt(BaseUrl);

        Assert.Contains("User-agent: *", robots);
        Assert.Contains("Allow: /", robots);
        Assert.Contains("Sitemap: https://example.test/sitemap.xml", robots);
        Assert.DoesNotContain("Disallow", robots);
    }

    [Fact]
    public void EveryPublishedRecipe_HasReadableTimesForSchemaOrg()
    {
        foreach (var recipe in RecipeData.LoadPublished())
        {
            Assert.True(RecipeExport.ToIsoDuration(recipe.PrepTime) is not null, $"{recipe.Slug}: prep time '{recipe.PrepTime}'");
            Assert.True(RecipeExport.ToIsoDuration(recipe.CookTime) is not null, $"{recipe.Slug}: cook time '{recipe.CookTime}'");
            Assert.True(RecipeExport.ToIsoDuration(recipe.TotalTime) is not null, $"{recipe.Slug}: total time '{recipe.TotalTime}'");
        }
    }

    [Fact]
    public void PublishedExports_NeverMentionTheSealedDraft()
    {
        var recipes = RecipeData.LoadPublished();

        Assert.DoesNotContain("impossible-sourdough", RecipeExport.ToLlmsFullTxt(recipes, BaseUrl), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("impossible-sourdough", RecipeExport.ToSitemapXml(recipes, BaseUrl), StringComparison.OrdinalIgnoreCase);
    }

    private static Recipe SampleRecipe() => new()
    {
        Id = 1,
        Slug = "test-brownies",
        Title = "Test Brownies",
        Description = "Fudgy.",
        ImageUrl = "/images/brownies.jpeg",
        PrepTime = "15 minutes",
        CookTime = "25-30 minutes",
        CoolTime = "1 hour",
        TotalTime = "2 hours 15 minutes",
        Servings = "16 brownies",
        Category = RecipeCategory.MainDishes,
        Difficulty = DifficultyLevel.Medium,
        DateAdded = new DateTime(2025, 5, 17),
        Tags = ["chocolate"],
        Ingredients = ["225g butter", "2 eggs"],
        Equipment = ["8x8 tin"],
        Instructions = ["Melt the butter.", "Bake."],
        Tips = ["Don't overmix."],
    };
}
