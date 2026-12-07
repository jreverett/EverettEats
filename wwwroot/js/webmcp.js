// WebMCP: hands browser-based AI agents (Gemini in Chrome, ChatGPT's agent and
// others as they add support) three read-only tools for the recipe notebook, so
// they can call them instead of clicking around the page. The tools read the
// same /api/recipes JSON the site serves to other agents.
//
// Browsers without WebMCP skip all of this. See
// https://developer.chrome.com/docs/ai/webmcp/imperative-api
(function () {
  const doc = globalThis.document;
  const modelContext = (doc && doc.modelContext) || (globalThis.navigator && globalThis.navigator.modelContext);
  if (!modelContext || typeof modelContext.registerTool !== 'function') {
    return;
  }

  const categories = ['Desserts', 'Main Dishes', 'Appetizers', 'Sides', 'Beverages', 'Breakfast', 'Snacks'];
  const readOnly = { readOnlyHint: true, untrustedContentHint: false, consequentialHint: false };
  let recipesPromise = null;

  async function loadRecipes(signal) {
    if (!recipesPromise) {
      recipesPromise = fetch('/api/recipes', { signal, headers: { Accept: 'application/json' } })
        .then(response => {
          if (!response.ok) {
            throw new Error(`Could not load recipes (HTTP ${response.status}).`);
          }
          return response.json();
        })
        .then(body => body.recipes)
        .catch(error => {
          recipesPromise = null; // let the next call try again
          throw error;
        });
    }
    return recipesPromise;
  }

  function summary(recipe) {
    return {
      slug: recipe.slug,
      title: recipe.title,
      description: recipe.description,
      category: recipe.category,
      difficulty: recipe.difficulty,
      totalTime: recipe.totalTime,
      servings: recipe.servings,
      tags: recipe.tags,
      url: recipe.url,
    };
  }

  function inCategory(recipe, category) {
    return !category || recipe.category.toLowerCase() === String(category).toLowerCase();
  }

  function matches(recipe, query) {
    const words = String(query || '').toLowerCase().split(/\s+/).filter(Boolean);
    const haystack = [recipe.title, recipe.description, ...recipe.tags, ...recipe.ingredients]
      .join('\n').toLowerCase();
    return words.every(word => haystack.includes(word));
  }

  const tools = [
    {
      name: 'list_recipes',
      title: 'List recipes',
      description: "List every recipe in Everett's Recipe Notebook, optionally in one category. Returns a short summary of each; use get_recipe with a slug for the full recipe.",
      inputSchema: {
        type: 'object',
        properties: {
          category: { type: 'string', enum: categories, description: 'Only list recipes in this category.' },
        },
      },
      annotations: readOnly,
      execute: async ({ category } = {}, { signal } = {}) => {
        const recipes = await loadRecipes(signal);
        return recipes.filter(r => inCategory(r, category)).map(summary);
      },
    },
    {
      name: 'search_recipes',
      title: 'Search recipes',
      description: 'Find recipes whose title, description, tags or ingredients contain every word of the query, e.g. "chocolate" or "lemon butter". Returns short summaries; use get_recipe with a slug for the full recipe.',
      inputSchema: {
        type: 'object',
        properties: {
          query: { type: 'string', description: 'Words to look for, such as an ingredient, dish or tag.' },
          category: { type: 'string', enum: categories, description: 'Only search this category.' },
        },
        required: ['query'],
      },
      annotations: readOnly,
      execute: async ({ query, category } = {}, { signal } = {}) => {
        const recipes = await loadRecipes(signal);
        return recipes.filter(r => inCategory(r, category) && matches(r, query)).map(summary);
      },
    },
    {
      name: 'get_recipe',
      title: 'Get recipe',
      description: 'Get one full recipe by its slug: ingredients, equipment, method, tips, times, servings and images.',
      inputSchema: {
        type: 'object',
        properties: {
          slug: { type: 'string', description: 'The recipe slug from list_recipes or search_recipes, e.g. "ultimate-fudgy-brownies".' },
        },
        required: ['slug'],
      },
      annotations: readOnly,
      execute: async ({ slug } = {}, { signal } = {}) => {
        const recipes = await loadRecipes(signal);
        const recipe = recipes.find(r => r.slug === String(slug || '').trim().toLowerCase());
        if (!recipe) {
          return `No recipe has the slug "${slug}". Call list_recipes or search_recipes to find the right slug.`;
        }
        return recipe;
      },
    },
  ];

  const registered = Promise.allSettled(
    tools.map(tool => Promise.resolve().then(() => modelContext.registerTool(tool))));
  if (typeof modelContext.waitForToolsUntil === 'function') {
    modelContext.waitForToolsUntil(registered);
  }
})();
