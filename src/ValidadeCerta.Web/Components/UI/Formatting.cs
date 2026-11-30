using System.Globalization;

namespace ValidadeCerta.Web.Components.UI;

public static class Formatting
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static string Currency(decimal value) => value.ToString("C", PtBr);

    public static string DecimalInput(decimal? value, string format = "0.00") => value?.ToString(format, PtBr) ?? string.Empty;

    public static string Distance(double km)
        => km < 1
            ? $"{Math.Round(km * 1000):0} m"
            : $"{km.ToString("0.#", PtBr)} km";

    public static bool TryParseDecimal(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var cleaned = new string(text.Where(c => char.IsAsciiDigit(c) || c is ',' or '.' or '-').ToArray());
        if (cleaned.Contains(','))
            cleaned = cleaned.Replace(".", string.Empty).Replace(',', '.');

        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
