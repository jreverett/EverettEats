using System.Text.Json;
using EverettEats.Models;

/// <summary>
/// Reads the real wwwroot/data/recipes.json so tests can check every published recipe.
/// </summary>
internal static class RecipeData
{
    public static List<Recipe> LoadPublished()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var path = Path.Combine(directory.FullName, "wwwroot", "data", "recipes.json");
            if (File.Exists(path))
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                return JsonSerializer.Deserialize<List<Recipe>>(File.ReadAllText(path), options) ?? [];
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not find wwwroot/data/recipes.json above the test directory.");
    }

    public static Recipe BySlug(string slug) => LoadPublished().Single(r => r.Slug == slug);
}
