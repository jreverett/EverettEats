using EverettEats.Models;

namespace EverettEats.Services
{
    /// <summary>
    /// The handwritten sticky notes on recipe pages. Each note carries a rule for
    /// which recipes it suits, so a cheesecake never gets told to chill its dough.
    /// </summary>
    public static class StickyNotes
    {
        private static readonly StickyNote[] _notes =
        [
            new("Don't forget to check the pantry first!", _ => true),
            new("Read it all the way through before you start!", _ => true),
            new("Clean as you go. Future you says thanks!", _ => true),

            // Savoury cooking.
            new("Taste as you go. Recipes are a guide, not a law!", IsSavoury),
            new("Season in layers, not all at the end!", IsSavoury),

            // Butter.
            new("When in doubt, add butter!", r => Ingredient(r, "butter")),
            new("Room-temp butter is non-negotiable!", r => IngredientWithAll(r, "butter", "room temperature") || IngredientWithAll(r, "butter", "softened")),
            new("Cold butter makes flaky pastry. Every time!", r => Mentions(r, "pastry") && (IngredientWithAll(r, "butter", "cold") || IngredientWithAll(r, "butter", "chilled"))),

            // Baking.
            new("Weigh it, don't cup it. Baking is chemistry!", r => IsBaked(r) && Ingredient(r, "flour")),
            new("Don't open the oven door. I mean it!", IsBaked),
            new("Your oven lies. Trust the skewer!", r => IsBaked(r) && (Mentions(r, "skewer") || Mentions(r, "toothpick"))),
            new("Chill the dough. Patience is an ingredient!", r => Mentions(r, "dough") && (Mentions(r, "chill") || Mentions(r, "refrigerat"))),

            // Chocolate.
            new("Chocolate is a food group!", r => Ingredient(r, "chocolate") || Ingredient(r, "cocoa")),
            new("Sea salt on chocolate? Non-negotiable!", r => Ingredient(r, "chocolate")),
            new("Underbaked brownies beat overbaked brownies. Always!", r => r.Title.Contains("brownie", StringComparison.OrdinalIgnoreCase)),
        ];

        // Gets every note that suits the recipe. The general notes always qualify,
        // so the list is never empty.
        public static IReadOnlyList<string> For(Recipe recipe) =>
            _notes.Where(n => n.AppliesTo(recipe)).Select(n => n.Text).ToList();

        public static string Pick(Recipe recipe, Random random)
        {
            var notes = For(recipe);
            return notes[random.Next(notes.Count)];
        }

        private static bool IsSavoury(Recipe recipe) =>
            recipe.Category is RecipeCategory.MainDishes or RecipeCategory.Sides or RecipeCategory.Appetizers;

        private static bool IsBaked(Recipe recipe) => Mentions(recipe, "oven") && Mentions(recipe, "bake");

        private static bool Ingredient(Recipe recipe, string word) =>
            recipe.Ingredients.Any(i => i.Contains(word, StringComparison.OrdinalIgnoreCase));

        private static bool IngredientWithAll(Recipe recipe, params string[] words) =>
            recipe.Ingredients.Any(i => words.All(w => i.Contains(w, StringComparison.OrdinalIgnoreCase)));

        private static bool Mentions(Recipe recipe, string word) =>
            recipe.Title.Contains(word, StringComparison.OrdinalIgnoreCase)
            || recipe.Ingredients.Any(i => i.Contains(word, StringComparison.OrdinalIgnoreCase))
            || recipe.Instructions.Any(i => i.Contains(word, StringComparison.OrdinalIgnoreCase));

        private sealed record StickyNote(string Text, Func<Recipe, bool> AppliesTo);
    }
}
