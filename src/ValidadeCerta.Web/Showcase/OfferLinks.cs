using ValidadeCerta.Web.Common;

namespace ValidadeCerta.Web.Showcase;

public static class OfferLinks
{
    public static string Product(Guid id, string name) => $"/produto/{id}/{Slug.From(name)}";

    public static string Store(Guid id, string name) => $"/loja/{id}/{Slug.From(name)}";

    public static string WhatsApp(string digits, string message)
        => $"https://wa.me/55{digits}?text={Uri.EscapeDataString(message)}";
}
