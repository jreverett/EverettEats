using EverettEats.Models;
using Microsoft.Extensions.Caching.Memory;

namespace EverettEats.Services
{
    /// <summary>
    /// Plain-text and JSON endpoints for LLMs, agents and crawlers. They read the
    /// same recipes.json as the site, so a new recipe appears here automatically,
    /// and they never include the sealed Impossible Sourdough draft.
    /// </summary>
    public static class AgentEndpoints
    {
        private const string MarkdownContentType = "text/markdown; charset=utf-8";
        private const string TextContentType = "text/plain; charset=utf-8";

        public static IEndpointRouteBuilder MapAgentEndpoints(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/llms.txt", async (HttpContext context) =>
            {
                var recipes = await LoadRecipesAsync(context);
                return Results.Text(RecipeExport.ToLlmsTxt(recipes, BaseUrl(context)), TextContentType);
            });

            endpoints.MapGet("/llms-full.txt", async (HttpContext context) =>
            {
                var recipes = await LoadRecipesAsync(context);
                return Results.Text(RecipeExport.ToLlmsFullTxt(recipes, BaseUrl(context)), TextContentType);
            });

            endpoints.MapGet("/recipe/{slug}.md", async (string slug, HttpContext context) =>
            {
                var recipe = await CreateRecipeService(context).GetRecipeBySlugAsync(slug);
                return recipe is null
                    ? Results.NotFound()
                    : Results.Text(RecipeExport.ToMarkdown(recipe, BaseUrl(context)), MarkdownContentType);
            });

            endpoints.MapGet("/api/recipes", async (HttpContext context) =>
            {
                var baseUrl = BaseUrl(context);
                var recipes = await LoadRecipesAsync(context);
                var models = recipes.Select(r => RecipeExport.ToApiModel(r, baseUrl)).ToList();
                return Results.Json(
                    new { site = RecipeExport.SiteName, count = models.Count, recipes = models },
                    RecipeExport.JsonOptions);
            });

            endpoints.MapGet("/api/recipes/{slug}", async (string slug, HttpContext context) =>
            {
                var recipe = await CreateRecipeService(context).GetRecipeBySlugAsync(slug);
                return recipe is null
                    ? Results.NotFound()
                    : Results.Json(RecipeExport.ToApiModel(recipe, BaseUrl(context)), RecipeExport.JsonOptions);
            });

            endpoints.MapGet("/sitemap.xml", async (HttpContext context) =>
            {
                var recipes = await LoadRecipesAsync(context);
                return Results.Text(RecipeExport.ToSitemapXml(recipes, BaseUrl(context)), "application/xml; charset=utf-8");
            });

            endpoints.MapGet("/robots.txt", (HttpContext context) =>
                Results.Text(RecipeExport.ToRobotsTxt(BaseUrl(context)), TextContentType));

            return endpoints;
        }

        public static string BaseUrl(HttpContext context)
        {
            var request = context.Request;
            return $"{request.Scheme}://{request.Host}{request.PathBase}";
        }

        private static Task<List<Recipe>> LoadRecipesAsync(HttpContext context) =>
            CreateRecipeService(context).GetAllRecipesAsync();

        // The scoped HttpClient registered for Blazor needs a NavigationManager,
        // which only exists inside a Blazor circuit, so build the service here with
        // a plain client. It still shares the app-wide recipes cache.
        private static RecipeService CreateRecipeService(HttpContext context)
        {
            var services = context.RequestServices;
            var client = services.GetRequiredService<IHttpClientFactory>().CreateClient();
            client.BaseAddress = new Uri($"{BaseUrl(context)}/");
            return new RecipeService(
                client,
                services.GetRequiredService<IMemoryCache>(),
                services.GetRequiredService<IWebHostEnvironment>());
        }
    }
}
