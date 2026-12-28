namespace Catalog.Api.Services.Stroydvor;

public static class StroydvorMaterialScope
{
    public static bool IsEligible(string? materialTypeName) =>
        materialTypeName?.Trim().ToUpperInvariant() is not (null or "" or "СТОЛЕШКА" or "СТОЛЕШКИ" or "СТОЛЕШНИЦА" or "СТОЛЕШНИЦЫ" or "АРХИВ");

    public static bool MatchesProduct(string materialTypeName, string productName, out string productMaterialType)
    {
        // Сравниваем столько целых слов в начале заголовка, сколько их в справочном типе.
        var words = materialTypeName.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        productMaterialType = string.Join(' ', productName.Split(' ', words.Length + 1).Take(words.Length));
        return words.Length > 0 && Normalize(string.Join(' ', words)) == Normalize(productMaterialType);
    }

    private static string Normalize(string materialTypeName) => materialTypeName.ToUpperInvariant() switch
    {
        "LDSP" => "ЛДСП",
        "LMDF" => "ЛМДФ",
        "HDF" => "ХДФ",
        "MDF" => "МДФ",
        var name => name
    };
}