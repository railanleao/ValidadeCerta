using System.Security.Cryptography;
using ValidadeCerta.Domain.Common;

namespace ValidadeCerta.Domain.ValueObjects;

public readonly record struct ReservationCode
{
    public const int Length = 6;
    private const int MaxValue = 1_000_000;
    private const int MaxAttempts = 100;

    public ReservationCode(string value)
    {
        if (value is null || value.Length != Length || !value.All(char.IsAsciiDigit))
            throw new DomainException($"O código de reserva deve ter {Length} dígitos numéricos.");

        Value = value;
    }

    public string Value { get; }

    public static ReservationCode Generate(IReadOnlySet<string>? codesInUse = null)
        => Generate(codesInUse, () => RandomNumberGenerator.GetInt32(MaxValue));

    internal static ReservationCode Generate(IReadOnlySet<string>? codesInUse, Func<int> nextNumber)
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var candidate = nextNumber().ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
            if (codesInUse is null || !codesInUse.Contains(candidate))
                return new ReservationCode(candidate);
        }

        throw new DomainException("Não foi possível gerar um código de reserva único.");
    }

    public override string ToString() => Value;
}
