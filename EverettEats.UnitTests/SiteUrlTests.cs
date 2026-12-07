using System.Text.Json;
using EverettEats.Services;
using Xunit;

public class SiteUrlTests
{
    [Theory]
    [InlineData("https://everetteats.co.uk", "http://everetteats.co.uk/", "https://everetteats.co.uk")]
    [InlineData("https://everetteats.co.uk/", "http://www.everetteats.co.uk", "https://everetteats.co.uk")]
    [InlineData(" https://everetteats.co.uk ", "http://127.0.0.1:5000/", "https://everetteats.co.uk")]
    [InlineData("", "http://localhost:5259/", "http://localhost:5259")]
    [InlineData(null, "http://localhost:5259", "http://localhost:5259")]
    public void BaseFor_PrefersTheConfiguredAddress(string? configured, string requestBase, string expected)
    {
        Assert.Equal(expected, new SiteUrl(configured).BaseFor(requestBase));
    }

    [Theory]
    [InlineData("https://everetteats.co.uk", "http://everetteats.co.uk/recipe/profiteroles", "http://everetteats.co.uk/", "https://everetteats.co.uk/recipe/profiteroles")]
    [InlineData("https://everetteats.co.uk", "http://everetteats.co.uk/", "http://everetteats.co.uk/", "https://everetteats.co.uk/")]
    [InlineData("https://everetteats.co.uk", "https://elsewhere.example/x", "http://everetteats.co.uk/", "https://elsewhere.example/x")]
    [InlineData("", "http://localhost:5259/recipe/x", "http://localhost:5259/", "http://localhost:5259/recipe/x")]
    public void Rewrite_MovesPageUrlsOntoThePublicAddress(string configured, string url, string requestBase, string expected)
    {
        Assert.Equal(expected, new SiteUrl(configured).Rewrite(url, requestBase));
    }

    [Theory]
    [InlineData("everetteats.co.uk")]
    [InlineData("ftp://everetteats.co.uk")]
    [InlineData("/relative")]
    public void Constructor_RejectsAddressesThatAreNotAbsoluteHttp(string configured)
    {
        Assert.Throws<InvalidOperationException>(() => new SiteUrl(configured));
    }

    [Fact]
    public void ProductionSettings_UseTheHttpsAddress()
    {
        var settings = JsonDocument.Parse(File.ReadAllText(RepoFile("appsettings.json")));
        Assert.Equal("https://everetteats.co.uk", settings.RootElement.GetProperty("SiteUrl").GetString());
    }

    [Fact]
    public void ProductionSettings_WebMcpOriginTrialTokenMatchesTheSite()
    {
        var settings = JsonDocument.Parse(File.ReadAllText(RepoFile("appsettings.json"))).RootElement;
        var token = settings.GetProperty("WebMcp").GetProperty("OriginTrialToken").GetString()!;

        // A token is a version byte, a 64-byte signature, a 4-byte length, then JSON.
        var bytes = Convert.FromBase64String(token);
        var payload = JsonDocument.Parse(bytes.AsMemory(69)).RootElement;

        Assert.Equal("WebMCP", payload.GetProperty("feature").GetString());
        Assert.Equal(
            $"{settings.GetProperty("SiteUrl").GetString()}:443",
            payload.GetProperty("origin").GetString());
    }

    private static string RepoFile(string name)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, name);
            if (File.Exists(path) && File.Exists(Path.Combine(directory.FullName, "Program.cs")))
            {
                return path;
            }
        }

        throw new FileNotFoundException($"Could not find {name} above the test directory.");
    }
}
