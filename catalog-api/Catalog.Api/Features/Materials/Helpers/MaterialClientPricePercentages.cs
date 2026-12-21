using Catalog.Api.Features.Materials.Dto;
using Catalog.Database.AppConstants;
using Core.BaseEnums;

namespace Catalog.Api.Features.Materials.Helpers;

public sealed record MaterialClientPricePercentages(
    int PrivateClientPercentage,
    int WholesaleClientPercentage,
    int IndividualClientPercentage)
{
    public static MaterialClientPricePercentages From(IReadOnlyDictionary<string, int> percentages)
    {
        if (!percentages.TryGetValue($"{PricePercentageConstants.MaterialKeyPrefix}_{PriceTypeEnum.CUSTOM}", out var privatePercentage)
            || !percentages.TryGetValue($"{PricePercentageConstants.MaterialKeyPrefix}_{PriceTypeEnum.MEBEL}", out var wholesalePercentage)
            || !percentages.TryGetValue($"{PricePercentageConstants.MaterialKeyPrefix}_{PriceTypeEnum.KEY}", out var individualPercentage))
            throw new InvalidOperationException("Не заданы наценки на материал. Расчёт невозможен.");

        return new MaterialClientPricePercentages(privatePercentage, wholesalePercentage, individualPercentage);
    }

    public MaterialClientPricesDto GetPrices(decimal price, decimal supplierPrice) =>
        GetPrices(BasePrice(price, supplierPrice));

    internal MaterialClientPricesDto GetPrices(decimal basePrice) => new(
        ClientPrice(basePrice, PrivateClientPercentage),
        ClientPrice(basePrice, WholesaleClientPercentage),
        ClientPrice(basePrice, IndividualClientPercentage),
        PrivateClientPercentage, WholesaleClientPercentage, IndividualClientPercentage);

    internal static decimal BasePrice(decimal price, decimal supplierPrice) => supplierPrice > 0 ? supplierPrice : price;

    internal static decimal Multiplier(int percentage) => 1m + percentage / 100m;

    // Цена листа для клиента выдаётся в целых рублях: округляется итог после наценки, базовые цены не меняются.
    private static decimal ClientPrice(decimal basePrice, int percentage) =>
        decimal.Round(basePrice * Multiplier(percentage), 0, MidpointRounding.AwayFromZero);
}