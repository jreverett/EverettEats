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

Each recipe page also carries schema.org `Recipe` JSON-LD. To have an agent read your recipes, point it at `https://<your-site>/llms.txt`.
