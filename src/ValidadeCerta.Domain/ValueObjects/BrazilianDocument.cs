namespace ValidadeCerta.Domain.ValueObjects;

public static class BrazilianDocument
{
    public static string Digits(string? value) => new((value ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

    public static bool IsValid(string? value)
    {
        var digits = Digits(value);
        return digits.Length switch
        {
            11 => IsValidCpf(digits),
            14 => IsValidCnpj(digits),
            _ => false,
        };
    }

    public static bool IsValidWhatsApp(string? value) => NormalizeWhatsApp(value) is not null;

    public static string? NormalizeWhatsApp(string? value)
    {
        var digits = Digits(value);
        if (digits.Length is 12 or 13 && digits.StartsWith("55", StringComparison.Ordinal))
            digits = digits[2..];

        return digits.Length is 10 or 11 && digits[0] != '0' ? digits : null;
    }

    private static bool IsValidCpf(string digits)
    {
        if (digits.Distinct().Count() == 1)
            return false;

        return CheckDigit(digits, 9, [10, 9, 8, 7, 6, 5, 4, 3, 2]) == digits[9] - '0'
            && CheckDigit(digits, 10, [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]) == digits[10] - '0';
    }

    private static bool IsValidCnpj(string digits)
    {
        if (digits.Distinct().Count() == 1)
            return false;

        return CheckDigit(digits, 12, [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) == digits[12] - '0'
            && CheckDigit(digits, 13, [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) == digits[13] - '0';
    }

    private static int CheckDigit(string digits, int length, int[] weights)
    {
        var sum = 0;
        for (var i = 0; i < length; i++)
            sum += (digits[i] - '0') * weights[i];

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
