namespace ValidadeCerta.Domain.Common;

public static class Money
{
    public static decimal FloorToCents(decimal value) => Math.Floor(value * 100m) / 100m;
}
