namespace ServiceCenter.Services;

public static class Fmt
{
    /// <summary>Округление количества до 3 знаков.</summary>
    public static decimal Qty(decimal value) => Math.Round(value, 3, MidpointRounding.AwayFromZero);

    /// <summary>Округление денег до 2 знаков.</summary>
    public static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static string QtyText(decimal value) => Qty(value).ToString("0.###");
    public static string MoneyText(decimal value) => Money(value).ToString("N2");
}