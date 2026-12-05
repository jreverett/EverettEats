namespace EverettEats.Services
{
    /// <summary>
    /// The public JSON shape served at /api/recipes: category and difficulty as
    /// words, absolute URLs, and links to each recipe's page and Markdown copy.
    /// </summary>
    public class RecipeApiModel
    {
        public int Id { get; set; }

        public string Slug { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Url { get; set; } = string.Empty;

        public string MarkdownUrl { get; set; } = string.Empty;

        public List<string> Images { get; set; } = [];

        public string Category { get; set; } = string.Empty;

        public string Difficulty { get; set; } = string.Empty;

        public List<string> Tags { get; set; } = [];

        public string DateAdded { get; set; } = string.Empty;

        public string Servings { get; set; } = string.Empty;

        public string? PrepTime { get; set; }

        public string? CookTime { get; set; }

        public string? CoolTime { get; set; }

        public string? TotalTime { get; set; }

        public List<string> Ingredients { get; set; } = [];

        public List<string> Equipment { get; set; } = [];

        public List<string> Instructions { get; set; } = [];

        public List<string> Tips { get; set; } = [];
    }
}
