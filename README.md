# EverettEats
Personal site for hosting recipes

## Local Development

Requires [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0).

```bash
dotnet run --file Program.cs
```

The site will be available at `http://localhost:5259`.

For hot reload during development:

```bash
dotnet watch Program.cs
```

## For LLMs and agents

Every recipe is also served in machine-readable formats, generated from `wwwroot/data/recipes.json`:

| URL | What it is |
|---|---|
| `/llms.txt` | Start here: a guide to the site and a link to every recipe |
| `/llms-full.txt` | Every recipe in full, as one Markdown file |
| `/recipe/{slug}.md` | One recipe as Markdown |
| `/api/recipes`, `/api/recipes/{slug}` | Recipes as JSON, with category and difficulty as words and absolute URLs |
| `/sitemap.xml`, `/robots.txt` | For crawlers |

Each recipe page also carries schema.org `Recipe` JSON-LD, and every page links to these formats in a small note at the bottom. To have an agent read your recipes, point it at `https://<your-site>/llms.txt`.

**Markdown on request.** The home page, `/recipes` and `/recipe/{slug}` return Markdown instead of HTML when the request's `Accept` header prefers `text/markdown`, as Claude Code, OpenCode and Copilot CLI send. Browsers never ask for it, so people always get the normal page.

**WebMCP.** In browsers that support [WebMCP](https://developer.chrome.com/docs/ai/webmcp), `wwwroot/js/webmcp.js` gives browser-based agents three read-only tools: `list_recipes`, `search_recipes` and `get_recipe`. Chrome currently enables WebMCP through an [origin trial](https://developer.chrome.com/origintrials/#/view_trial/4163014905550602241): the token for `https://everetteats.co.uk` (not subdomains such as www) is in `WebMcp:OriginTrialToken` in `appsettings.json` and runs out on 30 Mar 2027, or with Chrome 162 if sooner. Renew it there, or override it with the `WebMcp__OriginTrialToken` environment variable. Without a token the tools still work for anyone with `chrome://flags/#enable-webmcp-testing` turned on.
