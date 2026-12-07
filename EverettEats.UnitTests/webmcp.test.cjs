const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname, '../wwwroot/js/webmcp.js'), 'utf8');

const recipes = [
  {
    slug: 'ultimate-fudgy-brownies', title: 'Ultimate Fudgy Brownies', description: 'Rich and fudgy.',
    category: 'Desserts', difficulty: 'Easy', totalTime: '2 hours', servings: '16', url: 'https://x/recipe/ultimate-fudgy-brownies',
    tags: ['chocolate'], ingredients: ['225g butter', '130g chocolate'], instructions: ['Bake.'], tips: [],
  },
  {
    slug: 'butter-chicken', title: 'Butter Chicken', description: 'Creamy curry.',
    category: 'Main Dishes', difficulty: 'Medium', totalTime: '1 hour 45 minutes', servings: '4', url: 'https://x/recipe/butter-chicken',
    tags: ['curry'], ingredients: ['50g butter', '600g chicken thighs'], instructions: ['Cook.'], tips: [],
  },
];

// Runs webmcp.js against a fake document.modelContext and returns the tools it
// registered, keyed by name, plus the number of /api/recipes fetches made.
async function loadTools({ api = 'document', fetchOk = true } = {}) {
  const registered = {};
  let fetches = 0;
  let waitedOn = null;
  const modelContext = {
    registerTool: tool => { registered[tool.name] = tool; return Promise.resolve(); },
    waitForToolsUntil: promise => { waitedOn = promise; },
  };
  const context = {
    document: api === 'document' ? { modelContext } : {},
    navigator: api === 'navigator' ? { modelContext } : {},
    fetch: async url => {
      fetches++;
      assert.equal(url, '/api/recipes');
      return fetchOk
        ? { ok: true, json: async () => ({ count: recipes.length, recipes }) }
        : { ok: false, status: 500 };
    },
    Promise,
  };
  vm.runInNewContext(source, context);
  if (waitedOn) {
    await waitedOn;
  }
  return { tools: registered, fetches: () => fetches, waitedOn };
}

test('registers three read-only tools on document.modelContext', async () => {
  const { tools, waitedOn } = await loadTools();
  assert.deepEqual(Object.keys(tools).sort(), ['get_recipe', 'list_recipes', 'search_recipes']);
  for (const tool of Object.values(tools)) {
    assert.equal(tool.annotations.readOnlyHint, true);
    assert.equal(tool.inputSchema.type, 'object');
    assert.ok(tool.description.length > 20);
    assert.equal(typeof tool.execute, 'function');
  }
  assert.ok(waitedOn, 'signals tool readiness with waitForToolsUntil');
});

test('falls back to the older navigator.modelContext', async () => {
  const { tools } = await loadTools({ api: 'navigator' });
  assert.equal(Object.keys(tools).length, 3);
});

test('does nothing in browsers without WebMCP', () => {
  assert.doesNotThrow(() => vm.runInNewContext(source, { document: {}, navigator: {}, Promise }));
  assert.doesNotThrow(() => vm.runInNewContext(source, { Promise }));
});

test('list_recipes returns summaries and filters by category', async () => {
  const { tools } = await loadTools();
  const all = await tools.list_recipes.execute({}, {});
  assert.equal(all.length, 2);
  assert.equal(all[0].ingredients, undefined, 'summaries leave out the full recipe');
  const mains = await tools.list_recipes.execute({ category: 'Main Dishes' }, {});
  assert.deepEqual(mains.map(r => r.slug), ['butter-chicken']);
});

test('search_recipes matches every word across title, tags and ingredients', async () => {
  const { tools } = await loadTools();
  const butter = await tools.search_recipes.execute({ query: 'butter' }, {});
  assert.deepEqual(butter.map(r => r.slug).sort(), ['butter-chicken', 'ultimate-fudgy-brownies']);
  const both = await tools.search_recipes.execute({ query: 'Butter CHOCOLATE' }, {});
  assert.deepEqual(both.map(r => r.slug), ['ultimate-fudgy-brownies']);
  const dessertsOnly = await tools.search_recipes.execute({ query: 'butter', category: 'Desserts' }, {});
  assert.deepEqual(dessertsOnly.map(r => r.slug), ['ultimate-fudgy-brownies']);
});

test('get_recipe returns the full recipe, or guidance for an unknown slug', async () => {
  const { tools, fetches } = await loadTools();
  const recipe = await tools.get_recipe.execute({ slug: 'butter-chicken' }, {});
  assert.deepEqual(recipe.ingredients, ['50g butter', '600g chicken thighs']);
  const missing = await tools.get_recipe.execute({ slug: 'impossible-sourdough' }, {});
  assert.match(missing, /No recipe has the slug "impossible-sourdough"/);
  assert.equal(fetches(), 1, 'recipes are fetched once and reused');
});

test('a failed fetch rejects and the next call retries', async () => {
  const { tools, fetches } = await loadTools({ fetchOk: false });
  await assert.rejects(tools.list_recipes.execute({}, {}), /HTTP 500/);
  await assert.rejects(tools.list_recipes.execute({}, {}), /HTTP 500/);
  assert.equal(fetches(), 2);
});
