using System.Globalization;

namespace Catalog.Api.Services.Stroydvor;

internal static class StroydvorSyncHistory
{
    public static string? DescribeChanges(decimal previousPrice, decimal price, string priceUnit, bool previousInStock, bool inStock)
    {
        var changes = new List<string>(2);
        if (previousPrice != price)
            changes.Add($"Цена за {priceUnit} — {FormatPrice(previousPrice)} → {FormatPrice(price)}");
        if (previousInStock != inStock)
            changes.Add($"Наличие — {(inStock ? "нет → есть" : "есть → нет")}");

        return changes.Count == 0 ? null : string.Join('\n', changes);
    }

    private static string FormatPrice(decimal price) => price.ToString("0.## ₽", CultureInfo.GetCultureInfo("ru-RU"));
}