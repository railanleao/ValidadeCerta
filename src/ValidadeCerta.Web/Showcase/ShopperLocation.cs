using System.Globalization;
using NetTopologySuite.Geometries;
using ValidadeCerta.Domain.Entities;

namespace ValidadeCerta.Web.Showcase;

public sealed record Neighborhood(string Key, string Name, double Latitude, double Longitude);

public sealed record ShopperLocation(Point Point, string Label, string? NeighborhoodKey, bool FromDevice)
{
    public const string CookieName = "vc_loc";

    public static readonly Neighborhood Center = new("centro", "Centro de Parauapebas", -6.0675, -49.9037);

    public static readonly IReadOnlyList<Neighborhood> Neighborhoods =
    [
        Center,
        new("alto-bonito", "Alto Bonito", -6.0512, -49.8835),
        new("beira-rio", "Beira Rio", -6.0761, -49.8850),
        new("bela-vista", "Bela Vista", -6.0808, -49.9009),
        new("cidade-jardim", "Cidade Jardim", -6.0647, -49.8643),
        new("cidade-nova", "Cidade Nova", -6.0657, -49.9064),
        new("liberdade", "Liberdade", -6.0812, -49.9104),
        new("novo-horizonte", "Novo Horizonte", -6.0574, -49.8948),
        new("primavera", "Primavera", -6.0617, -49.9102),
        new("rio-verde", "Rio Verde", -6.0772, -49.8943),
    ];

    public static ShopperLocation Resolve(HttpContext context, string? neighborhoodKey)
    {
        var neighborhood = Neighborhoods.FirstOrDefault(n => n.Key == neighborhoodKey);
        if (neighborhood is not null)
            return FromNeighborhood(neighborhood);

        if (TryReadCookie(context.Request.Cookies[CookieName], out var latitude, out var longitude))
            return new ShopperLocation(Store.CreateLocation(latitude, longitude), "você", null, true);

        return FromNeighborhood(Center);
    }

    private static ShopperLocation FromNeighborhood(Neighborhood neighborhood)
        => new(Store.CreateLocation(neighborhood.Latitude, neighborhood.Longitude), neighborhood.Name, neighborhood.Key, false);

    private static bool TryReadCookie(string? value, out double latitude, out double longitude)
    {
        latitude = longitude = 0;
        var parts = value?.Split('|');
        return parts is { Length: 2 }
            && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out latitude)
            && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out longitude)
            && latitude is >= -90 and <= 90
            && longitude is >= -180 and <= 180;
    }
}
