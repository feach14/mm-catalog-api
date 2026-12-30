using Catalog.Api.Features.Edges.Dto;
using Catalog.Api.Features.Edges.Helpers;
using Catalog.Api.Features.Materials.Dto;
using Catalog.Api.Features.Materials.Helpers;
using Catalog.Api.Features.Relations;
using Catalog.Database;
using Catalog.Database.Enums;
using Core.CQRS;

namespace Catalog.Api.Features.Materials.Public;

public sealed record GetMaterialQuery(int Id) : IQuery<GetMaterialQueryResult>;

public sealed record GetMaterialQueryResult(
    [property: Description("Id материала")] int Id,
    [property: Description("Название материала")] string Name,
    [property: Description("Артикул материала")] string Article,
    [property: Description("Категория")] PropertyDto Category,
    [property: Description("Размер материала")] PropertyDto SheetSize,
    [property: Description("Производитель")] PropertyDto Manufacturer,
    [property: Description("Тип материала")] PropertyDto MaterialType,
    [property: Description("Толщина материала")] PropertyDto Thickness,
    [property: Description("Изображения материала")] PublicMaterialImagesDto Images,
    [property: Description("Количество")] int Count,
    [property: Description("Признак: Комментарий к материалу обязателен при оформлении заявки(расчета)")] bool CommentOnMaterialIsRequired,
    [property: Description("Порядковый номер записи (для сортировки)")] int OrderByCol,
    [property: Description("Варианты кромок для распила")] CuttingEdgeOptionDto[] CuttingEdges,
    [property: Description("Все привязанные кромки")] PublicMaterialEdgeDto[] LinkedEdges,
    [property: Description("Комментарии для клиента")] string[] ClientComments,
    [property: Description("Материал есть в наличии")] bool InStock,
    [property: Description("Признак цены поставщика; true также при выключенной связи")] bool IsSupplierPrice,
    [property: Description("Цены для клиентов; null при скрытой цене")] MaterialClientPricesDto? ClientPrices);

public sealed record PublicMaterialEdgeDto(
    [property: Description("Id кромки")] int Id,
    [property: Description("Название")] string Name,
    [property: Description("Артикул")] string Article,
    [property: Description("Фактическая толщина, мм")] decimal Thickness,
    [property: Description("Ширина, мм")] decimal Width,
    [property: Description("Производитель")] string Manufacturer,
    [property: Description("Складская позиция")] bool IsStockItem,
    [property: Description("Изображения кромки")] PublicEdgeImagesDto Images,
    [property: Description("Название размера")] string SizeName,
    [property: Description("Единица продажи (Meter — погонный метр, Roll — бухта)"), JsonConverter(typeof(StrictStringEnumConverter))] EdgeSaleUnitTypeEnum SaleUnitType,
    [property: Description("Длина бухты или кратность отреза в метрах")] decimal QuantityMultiple,
    [property: Description("Комментарии для клиента")] string[] ClientComments,
    [property: Description("Клиентские маркировки связи с материалом")] PropertyDto[] Markings,
    [property: Description("Цвет первого правила, все маркировки которого есть у связи, в формате #RRGGBB или null, если совпадений нет")] string? MarkingColor,
    [property: Description("Цены за метр или бухту в рублях. При скрытой цене или неизвестной наценке возвращается null")] PublicEdgeClientPricesDto? ClientPrices);

public sealed record PublicEdgeClientPricesDto(
    [property: Description("Цена для частного клиента")] decimal PrivateClientPrice,
    [property: Description("Цена для оптового клиента")] decimal WholesaleClientPrice,
    [property: Description("Цена для индивидуального клиента")] decimal IndividualClientPrice);

public class GetMaterialQueryHandler(
    CatalogDbContext dbContext) : IQueryHandler<GetMaterialQuery, GetMaterialQueryResult>
{
    public async Task<GetMaterialQueryResult> Handle(GetMaterialQuery query, CancellationToken ct)
    {
        var row = await dbContext.Materials.AsNoTracking()
            .Where(x => x.Id == query.Id && !x.HideOnSite && !x.Category.HideOnSite && !x.MaterialType.HideOnSite)
            .AsSingleQuery()
            .Select(x => new
            {
                Material = new GetMaterialQueryResult(
                    x.Id,
                    x.Name,
                    x.Article,
                    Category: new PropertyDto(x.CategoryId, x.Category.Name),
                    SheetSize: new PropertyDto(x.MaterialSheetSize.Id, x.MaterialSheetSize.Name),
                    Manufacturer: new PropertyDto(x.MaterialManufacturer.Id, x.MaterialManufacturer.Name),
                    MaterialType: new PropertyDto(x.MaterialType.Id, x.MaterialType.Name),
                    Thickness: new PropertyDto(x.MaterialThickness.Id, x.MaterialThickness.Name),
                    Images: new PublicMaterialImagesDto(
                        x.Images
                            .Where(image => image.ImageType == MaterialImageTypeEnum.Original)
                            .OrderBy(image => image.Id)
                            .Select(image => (Guid?)image.Guid)
                            .FirstOrDefault(),
                        x.Images
                            .Where(image => image.ImageType == MaterialImageTypeEnum.Thumbnail240)
                            .OrderBy(image => image.Id)
                            .Select(image => (Guid?)image.Guid)
                            .FirstOrDefault(),
                        x.Images
                            .Where(image => image.ImageType == MaterialImageTypeEnum.Thumbnail480)
                            .OrderBy(image => image.Id)
                            .Select(image => (Guid?)image.Guid)
                            .FirstOrDefault(),
                        x.Images
                            .Where(image => image.ImageType == MaterialImageTypeEnum.Original)
                            .OrderBy(image => image.Id)
                            .Select(image => image.IsNearWhite)
                            .FirstOrDefault(),
                        x.Images
                            .Where(image => image.ImageType == MaterialImageTypeEnum.Thumbnail240)
                            .OrderBy(image => image.Id)
                            .Select(image => image.IsNearWhite)
                            .FirstOrDefault(),
                        x.Images
                            .Where(image => image.ImageType == MaterialImageTypeEnum.Thumbnail480)
                            .OrderBy(image => image.Id)
                            .Select(image => image.IsNearWhite)
                            .FirstOrDefault()),
                    x.Count,
                    x.CommentOnMaterialIsRequired,
                    x.OrderByCol,
                    Array.Empty<CuttingEdgeOptionDto>(),
                    Array.Empty<PublicMaterialEdgeDto>(),
                    x.Comments.Where(comment => comment.IsForClient).OrderBy(comment => comment.Id)
                        .Select(comment => comment.Text).ToArray(),
                    x.Count > 0 && (!x.StroydvorProductId.HasValue || x.StroydvorInStock),
                    !x.StroydvorEnabled || x.StroydvorPrice > 0,
                    null),
                LinkedEdges = dbContext.MaterialEdgeLinks.AsNoTracking()
                    .Where(link => link.OwnerMaterialId == x.Id)
                    .OrderBy(link => link.Priority)
                    .ThenBy(link => link.EdgeId)
                    .Select(link => new
                    {
                        link.EdgeId,
                        link.Edge.Name,
                        link.Edge.Article,
                        link.Edge.Size.Thickness,
                        link.Edge.Size.Width,
                        Manufacturer = link.Edge.Manufacturer.Name,
                        link.Edge.IsStockItem,
                        Images = new PublicEdgeImagesDto(
                            link.Edge.Images.Where(image => image.ImageType == EdgeImageTypeEnum.Original)
                                .Select(image => (Guid?)image.Guid).SingleOrDefault(),
                            link.Edge.Images.Where(image => image.ImageType == EdgeImageTypeEnum.Thumbnail240)
                                .Select(image => (Guid?)image.Guid).SingleOrDefault()),
                        SizeName = link.Edge.Size.Name,
                        link.Edge.SaleUnit.SaleUnitType,
                        QuantityMultiple = link.Edge.SaleUnit.Length,
                        ClientComments = link.Edge.Comments.Where(comment => comment.IsForClient)
                            .OrderBy(comment => comment.Id).Select(comment => comment.Text).ToArray(),
                        Markings = link.Markings.OrderBy(marking => marking.Marking.OrderByCol)
                            .Select(marking => new PropertyDto(marking.MarkingId, marking.Marking.Name)).ToArray(),
                        link.Edge.Price,
                        link.Edge.StroydvorPrice
                    }).ToArray(),
                x.Price,
                x.StroydvorPrice,
                x.HidePriceOnSite
            })
            .SingleOrDefaultAsync(ct)
            ?? throw new BadHttpRequestException($"Материал с id={query.Id} не найден");
        var hasEdges = row.LinkedEdges.Length > 0;
        var colors = await RelationMarkingColors.LoadAsync(dbContext, ct);
        var percentages = row.HidePriceOnSite
            ? null
            : await dbContext.PricePercentages.AsNoTracking()
                .Where(percentage => percentage.AppliesTo == PricePercentageTargetEnum.MATERIAL
                    || (hasEdges && percentage.AppliesTo == PricePercentageTargetEnum.EDGE))
                .Select(percentage => new { percentage.Key, percentage.Value })
                .ToDictionaryAsync(percentage => percentage.Key, percentage => percentage.Value, ct);
        var edgePercentages = percentages is not null && hasEdges ? EdgeClientPricePercentages.From(percentages) : null;
        var linkedEdges = row.LinkedEdges.Select(edge =>
        {
            var prices = edgePercentages?.GetPrices(edge.Thickness, edge.Price, edge.StroydvorPrice);
            return new PublicMaterialEdgeDto(edge.EdgeId, edge.Name, edge.Article, edge.Thickness, edge.Width,
                edge.Manufacturer, edge.IsStockItem, edge.Images, edge.SizeName, edge.SaleUnitType,
                edge.QuantityMultiple, edge.ClientComments,
                edge.Markings.Where(marking => ClientRelationMarkings.IsVisible(marking.Name)).ToArray(),
                colors.GetColor(edge.Markings),
                prices is null ? null : new PublicEdgeClientPricesDto(prices.PrivateClientPrice,
                    prices.WholesaleClientPrice, prices.IndividualClientPrice));
        }).ToArray();
        return row.Material with
        {
            LinkedEdges = linkedEdges,
            CuttingEdges = CuttingEdgeSelection.GetOptions(linkedEdges
                .Select(edge => new LinkedEdge(edge.Thickness, edge.IsStockItem, edge.Markings)).ToArray(), colors),
            ClientPrices = percentages is null ? null : MaterialClientPricePercentages.From(percentages)
                .GetPrices(row.Price, row.StroydvorPrice)
        };
    }
}