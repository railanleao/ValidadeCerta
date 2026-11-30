using System.Globalization;

namespace ValidadeCerta.Web.Components.UI;

public static class Formatting
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static string Currency(decimal value) => value.ToString("C", PtBr);

    public static string Distance(double km)
        => km < 1
            ? $"{Math.Round(km * 1000):0} m"
            : $"{km.ToString("0.#", PtBr)} km";
}
