namespace ValidadeCerta.Web.Common;

public sealed record SiteUrl(string BaseUrl)
{
    public const string DefaultBaseUrl = "http://localhost:5011/";

    public static SiteUrl From(IConfiguration configuration)
    {
        var url = configuration["Site:BaseUrl"];
        if (string.IsNullOrWhiteSpace(url))
            url = configuration["RENDER_EXTERNAL_URL"];
        if (string.IsNullOrWhiteSpace(url))
            url = DefaultBaseUrl;

        return new SiteUrl(url.TrimEnd('/') + "/");
    }

    public string To(string path) => BaseUrl + path.TrimStart('/');
}
