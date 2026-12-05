using EverettEats.Models;
using EverettEats.Services;
using Xunit;

public class StickyNotesTests
{
    private const string ChillTheDough = "Chill the dough. Patience is an ingredient!";
    private const string Brownies = "Underbaked brownies beat overbaked brownies. Always!";

    [Theory]
    [InlineData("new-york-vanilla-cheesecake-raspberry-passion-fruit")]
    [InlineData("japanese-jiggly-cheesecake")]
    public void Cheesecakes_NeverGetToldToChillTheDough(string slug)
    {
        Assert.DoesNotContain(ChillTheDough, StickyNotes.For(RecipeData.BySlug(slug)));
    }

    [Fact]
    public void LemonMeringuePie_CanGetTheChillTheDoughNote()
    {
        Assert.Contains(ChillTheDough, StickyNotes.For(RecipeData.BySlug("classic-lemon-meringue-pie")));
    }

    [Fact]
    public void BrownieNote_OnlyShowsOnBrownies()
    {
        foreach (var recipe in RecipeData.LoadPublished())
        {
            var expected = recipe.Slug == "ultimate-fudgy-brownies";
            Assert.Equal(expected, StickyNotes.For(recipe).Contains(Brownies));
        }
    }

    [Fact]
    public void SavouryRecipes_GetNoBakingOrChocolateNotes()
    {
        var notes = StickyNotes.For(RecipeData.BySlug("twice-cooked-pork-belly-sticky-glaze"));

        Assert.DoesNotContain("Chocolate is a food group!", notes);
        Assert.DoesNotContain("Weigh it, don't cup it. Baking is chemistry!", notes);
        Assert.DoesNotContain("Don't open the oven door. I mean it!", notes);
        Assert.Contains("Season in layers, not all at the end!", notes);
    }

    [Fact]
    public void ChocolateNotes_NeedChocolate()
    {
        var notes = StickyNotes.For(RecipeData.BySlug("classic-lemon-drizzle-cake"));

        Assert.DoesNotContain("Chocolate is a food group!", notes);
        Assert.DoesNotContain("Sea salt on chocolate? Non-negotiable!", notes);
    }

    [Fact]
    public void EveryRecipe_HasAtLeastOneNote()
    {
        Assert.NotEmpty(StickyNotes.For(new Recipe()));
        foreach (var recipe in RecipeData.LoadPublished())
        {
            Assert.NotEmpty(StickyNotes.For(recipe));
        }
    }

    [Fact]
    public void Pick_ReturnsANoteThatSuitsTheRecipe()
    {
        var recipe = RecipeData.BySlug("new-york-vanilla-cheesecake-raspberry-passion-fruit");
        var random = new Random(42);

        for (var i = 0; i < 200; i++)
        {
            Assert.Contains(StickyNotes.Pick(recipe, random), StickyNotes.For(recipe));
        }
    }
}
