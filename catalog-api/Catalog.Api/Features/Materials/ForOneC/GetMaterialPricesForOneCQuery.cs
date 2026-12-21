using Catalog.Api.Features.Materials.Helpers;
using Catalog.Database;
using Catalog.Database.Enums;
using Core.CQRS;

namespace Catalog.Api.Features.Materials.ForOneC;

public sealed record GetMaterialPricesForOneCQuery(DateTimeOffset? DateFrom)
    : IQuery<GetMaterialPricesForOneCQueryResult>;

public sealed record GetMaterialPricesForOneCQueryResult(
    [property: Description("Материалы")] MaterialPriceForOneCDto[] Items);

public sealed record MaterialPriceForOneCDto(
    [property: Description("Id")] int Id,
    [property: Description("Полное название")] string Name,
    [property: Description("Артикул")] string Article,
    [property: Description("Цена за лист для частного клиента (CUSTOM), целые рубли")] decimal PriceCustom,
    [property: Description("Цена за лист для оптового клиента (MEBEL), целые рубли")] decimal PriceMebel,
    [property: Description("Цена за лист для индивидуального клиента (KEY), целые рубли")] decimal PriceKey);

public sealed class GetMaterialPricesForOneCQueryHandler(CatalogDbContext dbContext)
    : IQueryHandler<GetMaterialPricesForOneCQuery, GetMaterialPricesForOneCQueryResult>
{
    public async Task<GetMaterialPricesForOneCQueryResult> Handle(GetMaterialPricesForOneCQuery query, CancellationToken ct)
    {
        var materials = dbContext.Materials.AsNoTracking()
            .Where(x => !x.HideInLk && !x.Category.HideInLk);
        if (query.DateFrom is { } dateFrom)
        {
            var fromUtc = dateFrom.ToUniversalTime();
            materials = materials.Where(x => x.PricesChangedAt >= fromUtc);
        }

        var rows = await materials.OrderBy(x => x.OrderByCol)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Article,
                x.Price,
                x.StroydvorPrice,
                MaterialTypeName = x.MaterialType.Name,
                Thickness = x.MaterialThickness.Value,
                x.MaterialSheetSize.Height,
                x.MaterialSheetSize.Width,
                ManufacturerName = x.MaterialManufacturer.Name
            })
            .ToArrayAsync(ct);
        if (rows.Length == 0)
            return new GetMaterialPricesForOneCQueryResult([]);

        var percentages = MaterialClientPricePercentages.From(await dbContext.PricePercentages.AsNoTracking()
            .Where(percentage => percentage.AppliesTo == PricePercentageTargetEnum.MATERIAL)
            .ToDictionaryAsync(percentage => percentage.Key, percentage => percentage.Value, ct));
        var items = rows.Select(x =>
        {
            var prices = percentages.GetPrices(x.Price, x.StroydvorPrice);
            var name = MaterialNameHelper.GetFullName(x.Name, x.MaterialTypeName, x.Thickness, x.Height, x.Width, x.ManufacturerName);
            return new MaterialPriceForOneCDto(x.Id, name, x.Article,
                prices.PrivateClientPrice, prices.WholesaleClientPrice, prices.IndividualClientPrice);
        }).ToArray();
        return new GetMaterialPricesForOneCQueryResult(items);
    }
}