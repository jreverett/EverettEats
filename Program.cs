#:sdk Microsoft.NET.Sdk.Web
#:property TargetFramework=net11.0
#:property AssemblyName=EverettEats
#:property RootNamespace=EverettEats
#:property PublishAot=false
#:property EnableDefaultItems=true
#:property EnableDefaultCompileItems=true
#:property FileBasedProgramCanSkipMSBuild=false
#:property DefaultItemExcludes=$(DefaultItemExcludes);EverettEats.UnitTests/**;artifacts/**;publish/**;Program.cs
#:property EnforceCodeStyleInBuild=true
#:property EnableNETAnalyzers=true
#:property AnalysisLevel=latest
#:property GenerateDocumentationFile=true
#:property NoWarn=$(NoWarn);CS1591
#:package StyleCop.Analyzers@1.2.0-beta.556

using EverettEats.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// Large draft content uses bounded streaming interop, preserving SignalR's
// default 32 KB incoming-message limit for every anonymous circuit.
builder.Services.AddServerSideBlazor();

// Enable response compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;

    // Markdown is served to AI agents and isn't in the default list.
    options.MimeTypes = Microsoft.AspNetCore.ResponseCompression.ResponseCompressionDefaults.MimeTypes.Append("text/markdown");
});

// Register memory cache
builder.Services.AddMemoryCache();

// Register HttpClient factory
builder.Services.AddHttpClient();

// Register HttpClient for accessing static files (recipes.json, etc.)
builder.Services.AddScoped<HttpClient>(sp =>
{
    var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
    var navigationManager = sp.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
    var client = httpClientFactory.CreateClient();
    client.BaseAddress = new Uri(navigationManager.BaseUri);
    return client;
});

builder.Services.AddScoped<IRecipeService, RecipeService>();

// Public https:// address for links the site writes about itself (behind Cloudflare
// the app itself only sees http://).
builder.Services.AddSingleton<SiteUrl>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// IMPORTANT: UseStaticFiles must come before UseRouting
app.UseStaticFiles();

app.UseRouting();

// Enable response compression
app.UseResponseCompression();

// Answer agents that ask for Markdown (Accept: text/markdown) with Markdown.
app.UseMarkdownForAgents();

// llms.txt, Markdown and JSON views of the recipes for LLMs, agents and crawlers.
app.MapAgentEndpoints();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
