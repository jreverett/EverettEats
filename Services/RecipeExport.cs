using System.Globalization;
using System.Security;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using EverettEats.Models;

namespace EverettEats.Services
{
    /// <summary>
    /// Turns recipes into machine-friendly formats (schema.org JSON-LD, Markdown,
    /// llms.txt, sitemap and a plain JSON API shape) so search engines, LLMs and
    /// agents can read them without scraping the notebook-styled HTML.
    /// </summary>
    public static partial class RecipeExport
    {
        public const string SiteName = "Everett's Recipe Notebook";

        public const string SiteSummary =
            "A personal recipe notebook of tried-and-tested home cooking and baking, from fudgy brownies and cheesecakes to butter chicken and twice-cooked pork belly.";

        // Served as application/json, never inside HTML, so accented titles such as
        // "Bánh Bò Nướng" can stay readable instead of becoming \u escapes.
        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        public static JsonSerializerOptions JsonOptions => _jsonOptions;

        public static string CategoryName(RecipeCategory category) => category switch
        {
            RecipeCategory.MainDishes => "Main Dishes",
            _ => category.ToString(),
        };

        public static string DifficultyName(DifficultyLevel difficulty) => difficulty.ToString();

        // Converts a free-text time such as "25-30 minutes" or "3 hours 30 minutes
        // (includes cooling)" to an ISO 8601 duration ("PT25M", "PT3H30M"). Ranges
        // use their lower bound. Returns null when no time can be read.
        public static string? ToIsoDuration(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            var totalMinutes = 0d;
            var found = false;
            foreach (Match match in DurationPartRegex().Matches(text))
            {
                var value = double.Parse(match.Groups["value"].Value, CultureInfo.InvariantCulture);
                var unit = match.Groups["unit"].Value.ToLowerInvariant();
                totalMinutes += unit.StartsWith('h') ? value * 60 : value;
                found = true;
            }

            if (!found || totalMinutes <= 0)
            {
                return null;
            }

            var minutes = (int)Math.Round(totalMinutes);
            var hours = minutes / 60;
            var remainder = minutes % 60;
            var builder = new StringBuilder("PT");
            if (hours > 0)
            {
                builder.Append(hours.ToString(CultureInfo.InvariantCulture)).Append('H');
            }

            if (remainder > 0)
            {
                builder.Append(remainder.ToString(CultureInfo.InvariantCulture)).Append('M');
            }

            return builder.ToString();
        }

        public static string RecipeUrl(Recipe recipe, string baseUrl) => $"{Trim(baseUrl)}/recipe/{recipe.Slug}";

        public static string MarkdownUrl(Recipe recipe, string baseUrl) => $"{RecipeUrl(recipe, baseUrl)}.md";

        public static string AbsoluteUrl(string path, string baseUrl)
        {
            if (string.IsNullOrEmpty(path) || path.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            return $"{Trim(baseUrl)}/{path.TrimStart('/')}";
        }

        public static List<string> AllImages(Recipe recipe, string baseUrl)
        {
            var images = new List<string>();
            if (!string.IsNullOrEmpty(recipe.ImageUrl))
            {
                images.Add(AbsoluteUrl(recipe.ImageUrl, baseUrl));
            }

            images.AddRange(recipe.GalleryImages
                .Where(i => !string.IsNullOrEmpty(i))
                .Select(i => AbsoluteUrl(i, baseUrl)));
            return images;
        }

        // Builds the schema.org Recipe object for a recipe page.
        public static Dictionary<string, object> ToSchemaOrg(Recipe recipe, string baseUrl)
        {
            var data = new Dictionary<string, object>
            {
                ["@context"] = "https://schema.org",
                ["@type"] = "Recipe",
                ["name"] = recipe.Title,
                ["url"] = RecipeUrl(recipe, baseUrl),
                ["author"] = new Dictionary<string, object> { ["@type"] = "Organization", ["name"] = "Everett Eats" },
                ["datePublished"] = recipe.DateAdded.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["recipeCategory"] = CategoryName(recipe.Category),
                ["recipeIngredient"] = recipe.Ingredients,
                ["recipeInstructions"] = recipe.Instructions
                    .Select(step => new Dictionary<string, object> { ["@type"] = "HowToStep", ["text"] = step })
                    .ToList(),
            };

            AddIfPresent(data, "description", recipe.Description);
            AddIfPresent(data, "recipeYield", recipe.Servings);
            AddIfPresent(data, "prepTime", ToIsoDuration(recipe.PrepTime));
            AddIfPresent(data, "cookTime", ToIsoDuration(recipe.CookTime));
            AddIfPresent(data, "totalTime", ToIsoDuration(recipe.TotalTime));

            var images = AllImages(recipe, baseUrl);
            if (images.Count > 0)
            {
                data["image"] = images;
            }

            if (recipe.Tags.Count > 0)
            {
                data["keywords"] = string.Join(", ", recipe.Tags);
            }

            if (recipe.Equipment.Count > 0)
            {
                data["tool"] = recipe.Equipment
                    .Select(item => new Dictionary<string, object> { ["@type"] = "HowToTool", ["name"] = item })
                    .ToList();
            }

            return data;
        }

        // Serialises the schema.org data for embedding in a <script> tag. The
        // default encoder escapes < and >, so recipe text can never close the tag.
        public static string ToJsonLd(Recipe recipe, string baseUrl) =>
            JsonSerializer.Serialize(ToSchemaOrg(recipe, baseUrl));

        public static RecipeApiModel ToApiModel(Recipe recipe, string baseUrl) => new()
        {
            Id = recipe.Id,
            Slug = recipe.Slug,
            Title = recipe.Title,
            Description = recipe.Description,
            Url = RecipeUrl(recipe, baseUrl),
            MarkdownUrl = MarkdownUrl(recipe, baseUrl),
            Images = AllImages(recipe, baseUrl),
            Category = CategoryName(recipe.Category),
            Difficulty = DifficultyName(recipe.Difficulty),
            Tags = recipe.Tags,
            DateAdded = recipe.DateAdded.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Servings = recipe.Servings,
            PrepTime = NullIfEmpty(recipe.PrepTime),
            CookTime = NullIfEmpty(recipe.CookTime),
            CoolTime = NullIfEmpty(recipe.CoolTime),
            TotalTime = NullIfEmpty(recipe.TotalTime),
            Ingredients = recipe.Ingredients,
            Equipment = recipe.Equipment,
            Instructions = recipe.Instructions,
            Tips = recipe.Tips,
        };

        public static string ToMarkdown(Recipe recipe, string baseUrl)
        {
            var md = new StringBuilder();
            md.Append("# ").AppendLine(recipe.Title).AppendLine();

            if (!string.IsNullOrWhiteSpace(recipe.Description))
            {
                md.Append("> ").AppendLine(recipe.Description).AppendLine();
            }

            md.Append("- **Web page:** ").AppendLine(RecipeUrl(recipe, baseUrl));
            md.Append("- **Category:** ").AppendLine(CategoryName(recipe.Category));
            md.Append("- **Difficulty:** ").AppendLine(DifficultyName(recipe.Difficulty));
            AppendField(md, "Serves", recipe.Servings);
            AppendField(md, "Prep time", recipe.PrepTime);
            AppendField(md, "Cook time", recipe.CookTime);
            AppendField(md, "Cool/chill time", recipe.CoolTime);
            AppendField(md, "Total time", recipe.TotalTime);
            if (recipe.Tags.Count > 0)
            {
                md.Append("- **Tags:** ").AppendLine(string.Join(", ", recipe.Tags));
            }

            md.Append("- **Added:** ").AppendLine(recipe.DateAdded.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

            var images = AllImages(recipe, baseUrl);
            if (images.Count > 0)
            {
                md.AppendLine();
                foreach (var image in images)
                {
                    md.Append("![").Append(recipe.Title).Append("](").Append(image).AppendLine(")");
                }
            }

            AppendList(md, "Ingredients", recipe.Ingredients, ordered: false);
            AppendList(md, "Equipment", recipe.Equipment, ordered: false);
            AppendList(md, "Method", recipe.Instructions, ordered: true);
            AppendList(md, "Tips", recipe.Tips, ordered: false);

            return md.ToString();
        }

        public static string ToLlmsTxt(IEnumerable<Recipe> recipes, string baseUrl)
        {
            var root = Trim(baseUrl);
            var md = new StringBuilder();
            md.Append("# ").AppendLine(SiteName).AppendLine();
            md.Append("> ").AppendLine(SiteSummary).AppendLine();
            md.AppendLine("Every recipe is available in several formats. For the quickest, most complete answer, fetch one of these instead of the HTML pages:");
            md.AppendLine();
            md.Append("- All recipes in full, as one Markdown file: ").Append(root).AppendLine("/llms-full.txt");
            md.Append("- All recipes as JSON: ").Append(root).AppendLine("/api/recipes");
            md.Append("- One recipe as JSON: ").Append(root).AppendLine("/api/recipes/{slug}");
            md.Append("- One recipe as Markdown: ").Append(root).AppendLine("/recipe/{slug}.md");
            md.Append("- One recipe as a web page (includes schema.org Recipe JSON-LD): ").Append(root).AppendLine("/recipe/{slug}");
            md.AppendLine();
            md.AppendLine("Requesting any of the web pages above (or the home page) with an Accept header that prefers text/markdown returns Markdown instead of HTML.");
            md.AppendLine("In browsers that support WebMCP, every page also registers read-only tools: list_recipes, search_recipes and get_recipe.");
            md.AppendLine();
            md.AppendLine("Times are written as the cook would say them (e.g. \"25-30 minutes\"); the JSON-LD on each web page also gives ISO 8601 durations.");

            foreach (var group in recipes.GroupBy(r => r.Category).OrderBy(g => g.Key))
            {
                md.AppendLine().Append("## ").AppendLine(CategoryName(group.Key)).AppendLine();
                foreach (var recipe in group.OrderBy(r => r.Title, StringComparer.OrdinalIgnoreCase))
                {
                    md.Append("- [").Append(recipe.Title).Append("](").Append(MarkdownUrl(recipe, baseUrl)).Append(')');
                    if (!string.IsNullOrWhiteSpace(recipe.Description))
                    {
                        md.Append(": ").Append(recipe.Description);
                    }

                    md.AppendLine();
                }
            }

            return md.ToString();
        }

        public static string ToLlmsFullTxt(IEnumerable<Recipe> recipes, string baseUrl)
        {
            var md = new StringBuilder();
            md.Append("# ").Append(SiteName).AppendLine(": every recipe").AppendLine();
            md.Append("> ").AppendLine(SiteSummary).AppendLine();
            md.Append("Index of recipes: ").Append(Trim(baseUrl)).AppendLine("/llms.txt");

            foreach (var recipe in recipes)
            {
                md.AppendLine().AppendLine("---").AppendLine();
                md.Append(DemoteHeadings(ToMarkdown(recipe, baseUrl)));
            }

            return md.ToString();
        }

        public static string ToSitemapXml(IEnumerable<Recipe> recipes, string baseUrl)
        {
            var root = Trim(baseUrl);
            var xml = new StringBuilder();
            xml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            xml.AppendLine("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
            AppendSitemapUrl(xml, $"{root}/", null);
            AppendSitemapUrl(xml, $"{root}/recipes", null);
            foreach (var recipe in recipes)
            {
                AppendSitemapUrl(xml, RecipeUrl(recipe, baseUrl), recipe.DateAdded);
            }

            xml.AppendLine("</urlset>");
            return xml.ToString();
        }

        public static string ToRobotsTxt(string baseUrl)
        {
            return $"""
                # Recipes are free for people, search engines, LLMs and agents to read.
                # Start at /llms.txt for a guide to the machine-readable formats.
                User-agent: *
                Allow: /

                Sitemap: {Trim(baseUrl)}/sitemap.xml

                """;
        }

        [GeneratedRegex(@"(?<value>\d+(?:\.\d+)?)(?:\s*-\s*\d+(?:\.\d+)?)?\s*(?<unit>hours?|hrs?|h|minutes?|mins?|m)\b", RegexOptions.IgnoreCase)]
        private static partial Regex DurationPartRegex();

        // Nests each recipe under the file's own title: "# Recipe" becomes "## Recipe"
        // and its "## Method" sections become "### Method".
        private static string DemoteHeadings(string markdown) =>
            string.Join('\n', markdown.Split('\n').Select(line => line.StartsWith('#') ? "#" + line : line));

        private static void AppendSitemapUrl(StringBuilder xml, string url, DateTime? lastModified)
        {
            xml.Append("  <url><loc>").Append(SecurityElement.Escape(url)).Append("</loc>");
            if (lastModified.HasValue)
            {
                xml.Append("<lastmod>")
                    .Append(lastModified.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                    .Append("</lastmod>");
            }

            xml.AppendLine("</url>");
        }

        private static void AppendField(StringBuilder md, string label, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                md.Append("- **").Append(label).Append(":** ").AppendLine(value);
            }
        }

        private static void AppendList(StringBuilder md, string heading, List<string> items, bool ordered)
        {
            if (items.Count == 0)
            {
                return;
            }

            md.AppendLine().Append("## ").AppendLine(heading).AppendLine();
            for (var i = 0; i < items.Count; i++)
            {
                md.Append(ordered ? $"{i + 1}. " : "- ").AppendLine(items[i]);
            }
        }

        private static void AddIfPresent(Dictionary<string, object> data, string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                data[key] = value;
            }
        }

        private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

        private static string Trim(string baseUrl) => baseUrl.TrimEnd('/');
    }
}
