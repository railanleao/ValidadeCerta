using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Infrastructure.Persistence;
using ValidadeCerta.Web.Common;
using ValidadeCerta.Web.Showcase;

namespace ValidadeCerta.Web.Seo;

public static class SeoEndpoints
{
    public static readonly IReadOnlyList<string> PublicPages =
        ["/", "/como-funciona", "/para-comerciantes", "/sobre", "/termos", "/privacidade"];

    public static readonly IReadOnlyList<string> PrivatePaths =
        ["/painel", "/admin", "/conta", "/reservas", "/q/", "/entrar", "/criar-conta", "/componentes", "/acesso-negado", "/not-found", "/Error"];

    private static readonly XNamespace SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    public static IEndpointRouteBuilder MapSeoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/robots.txt", ([FromServices] SiteUrl site) =>
            TypedResults.Text(RobotsTxt(site), "text/plain", Encoding.UTF8));

        endpoints.MapGet("/sitemap.xml", async ([FromServices] SiteUrl site, [FromServices] AppDbContext db, [FromServices] BusinessClock clock) =>
        {
            var stores = await db.Stores.AsNoTracking()
                .Where(Store.VisibleInShowcase)
                .OrderBy(s => s.Name)
                .Select(s => new { s.Id, s.Name })
                .ToListAsync();

            var products = await db.Products.AsNoTracking()
                .Where(Product.VisibleInShowcase(clock.Today))
                .Join(db.Stores.AsNoTracking().Where(Store.VisibleInShowcase), p => p.StoreId, s => s.Id, (p, _) => new { p.Id, p.Name })
                .OrderBy(p => p.Name)
                .ToListAsync();

            var paths = PublicPages
                .Concat(stores.Select(s => OfferLinks.Store(s.Id, s.Name)))
                .Concat(products.Select(p => OfferLinks.Product(p.Id, p.Name)));

            return TypedResults.Text(Sitemap(site, paths), "application/xml", Encoding.UTF8);
        });

        return endpoints;
    }

    public static string RobotsTxt(SiteUrl site)
    {
        var builder = new StringBuilder("User-agent: *\n");
        foreach (var path in PrivatePaths)
            builder.Append("Disallow: ").Append(path).Append('\n');
        builder.Append('\n').Append("Sitemap: ").Append(site.To("sitemap.xml")).Append('\n');
        return builder.ToString();
    }

    public static string Sitemap(SiteUrl site, IEnumerable<string> paths)
    {
        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(SitemapNamespace + "urlset",
                paths.Select(path => new XElement(SitemapNamespace + "url",
                    new XElement(SitemapNamespace + "loc", site.To(path))))));

        return document.Declaration + "\n" + document.ToString(SaveOptions.DisableFormatting);
    }
}
