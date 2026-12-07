namespace EverettEats.Services
{
    /// <summary>
    /// The site's public address for links it writes about itself (llms.txt,
    /// Markdown, JSON, sitemap, JSON-LD and social tags). Behind Cloudflare the
    /// app only sees plain HTTP, so links built from the request would say
    /// http://. Set "SiteUrl" (e.g. https://everetteats.co.uk) to fix them; when
    /// it is empty, as in local development, the request's own address is used.
    /// </summary>
    public class SiteUrl
    {
        private readonly string? _configured;

        public SiteUrl(IConfiguration configuration)
            : this(configuration["SiteUrl"])
        {
        }

        public SiteUrl(string? configuredUrl)
        {
            if (string.IsNullOrWhiteSpace(configuredUrl))
            {
                return;
            }

            if (!Uri.TryCreate(configuredUrl.Trim(), UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            {
                throw new InvalidOperationException($"SiteUrl must be an absolute http(s) URL, not '{configuredUrl}'.");
            }

            _configured = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
        }

        // The base address to put in links, with no trailing slash.
        public string BaseFor(string requestBaseUrl) => _configured ?? requestBaseUrl.TrimEnd('/');

        // Moves an absolute URL on the request's address onto the public one, e.g.
        // http://everetteats.co.uk/recipe/x -> https://everetteats.co.uk/recipe/x.
        public string Rewrite(string absoluteUrl, string requestBaseUrl)
        {
            var requestBase = requestBaseUrl.TrimEnd('/');
            if (_configured is null
                || !absoluteUrl.StartsWith(requestBase, StringComparison.OrdinalIgnoreCase))
            {
                return absoluteUrl;
            }

            return _configured + absoluteUrl[requestBase.Length..];
        }
    }
}
