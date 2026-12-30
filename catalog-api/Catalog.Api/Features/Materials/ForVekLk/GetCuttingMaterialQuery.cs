using Catalog.Api.Features.Edges.Dto;
using Catalog.Api.Features.Edges.Helpers;
using Catalog.Api.Features.Materials.Dto;
using Catalog.Api.Features.Materials.Helpers;
using Catalog.Api.Features.Relations;
using Catalog.Database;
using Catalog.Database.Enums;
using Core.CQRS;

namespace Catalog.Api.Features.Materials.ForVekLk;

public sealed record GetCuttingMaterialQuery(int Id) : IQuery<GetCuttingMaterialQueryResult>;

public sealed record GetCuttingMaterialQueryResult(
    [property: Description("Id")] int Id,
    [property: Description("Название")] string Name,
    [property: Description("Разрешена вторая позиция в заявке")] bool AllowSecondItemInOrder,
    [property: Description("Ссылка на внешний источник")] string? ExternalLink,
    [property: Description("Прикреплённые кромки")] CuttingMaterialEdgeDto[] Edges,
    [property: Description("Комментарии для клиента")] string[] ClientComments,
    [property: Description("Материал есть в наличии")] bool InStock,
    [property: Description("Признак цены поставщика; true также при выключенной связи")] bool IsSupplierPrice);

public sealed record CuttingMaterialEdgeDto(
    [property: Description("Id")] int Id,
    [property: Description("Полное название")] string Name,
    [property: Description("Название без добавления размера и пометки склада")] string DisplayName,
    [property: Description("Артикул")] string Article,
    [property: Description("Стоимость: за метр для Meter, за бухту для Roll, руб.")] decimal Price,
    [property: Description("Толщина, мм")] decimal Thickness,
    [property: Description("Толщина в заявке на распил, мм. Если кромка недоступна для ЛК, значение равно null")] decimal? CuttingThickness,
    [property: Description("Ширина, мм")] decimal Width,
    [property: Description("Производитель")] string Manufacturer,
    [property: Description("Складская позиция")] bool IsStockItem,
    [property: Description("Изображения кромки")] PublicEdgeImagesDto Images,
    [property: Description("Длина бухты или кратность отреза в метрах")] decimal QuantityMultiple,
    [property: Description("Тип: Meter — погонный метр, Roll — бухта"), JsonConverter(typeof(StrictStringEnumConverter))] EdgeSaleUnitTypeEnum SaleUnitType,
    [property: Description("Приоритет связи")] int Priority,
    [property: Description("Маркировки связи с материалом")] PropertyDto[] Markings,
    [property: Description("Цвет первого правила, все маркировки которого есть у связи, в формате #RRGGBB или null, если совпадений нет")] string? MarkingColor,
    [property: Description("Комментарии для клиента")] string[] ClientComments);

public sealed class GetCuttingMaterialQueryHandler(CatalogDbContext dbContext)
    : IQueryHandler<GetCuttingMaterialQuery, GetCuttingMaterialQueryResult>
{
    public async Task<GetCuttingMaterialQueryResult> Handle(GetCuttingMaterialQuery query, CancellationToken ct)
    {
        var material = await dbContext.Materials.AsNoTracking()
            .Where(x => x.Id == query.Id)
            .Select(x => new
            {
                x.Id,
                InStock = x.Count > 0 && (!x.StroydvorProductId.HasValue || x.StroydvorInStock),
                IsSupplierPrice = !x.StroydvorEnabled || x.StroydvorPrice > 0,
                x.Name,
                MaterialTypeName = x.MaterialType.Name,
                Thickness = x.MaterialThickness.Value,
                x.MaterialSheetSize.Height,
                x.MaterialSheetSize.Width,
                ManufacturerName = x.MaterialManufacturer.Name,
                x.AllowSecondItemInOrder,
                ExternalLink = string.IsNullOrWhiteSpace(x.ExternalLink) ? x.Category.ExternalLink : x.ExternalLink
            })
            .Concat(dbContext.ArchivedMaterials.AsNoTracking()
                .Where(x => x.Id == query.Id)
                .Select(x => new
                {
                    x.Id,
                    InStock = x.Count > 0 && (!x.StroydvorProductId.HasValue || x.StroydvorInStock),
                    IsSupplierPrice = !x.StroydvorEnabled || x.StroydvorPrice > 0,
                    x.Name,
                    MaterialTypeName = x.MaterialType.Name,
                    Thickness = x.MaterialThickness.Value,
                    x.MaterialSheetSize.Height,
                    x.MaterialSheetSize.Width,
                    ManufacturerName = x.MaterialManufacturer.Name,
                    x.AllowSecondItemInOrder,
                    ExternalLink = string.IsNullOrWhiteSpace(x.ExternalLink) ? x.Category.ExternalLink : x.ExternalLink
                }))
            .SingleOrDefaultAsync(ct)
            ?? throw new BadHttpRequestException("Материал не найден.");

        var links = await dbContext.MaterialEdgeLinks.AsNoTracking()
            .Where(link => link.OwnerMaterialId == material.Id)
            .OrderBy(link => link.Priority)
            .Select(link => new
            {
                link.Edge.Id,
                link.Edge.Name,
                link.Edge.Article,
                Price = link.Edge.StroydvorPrice > 0 ? link.Edge.StroydvorPrice : link.Edge.Price,
                SizeName = link.Edge.Size.Name,
                SupplierName = link.Edge.Supplier.Name,
                IncludeSupplierInEdgeName = link.Edge.Supplier.IncludeInEdgeName,
                link.Edge.Size.Thickness,
                link.Edge.Size.Width,
                Manufacturer = link.Edge.Manufacturer.Name,
                link.Edge.IsStockItem,
                Images = new PublicEdgeImagesDto(
                    link.Edge.Images.Where(image => image.ImageType == EdgeImageTypeEnum.Original)
                        .Select(image => (Guid?)image.Guid).SingleOrDefault(),
                    link.Edge.Images.Where(image => image.ImageType == EdgeImageTypeEnum.Thumbnail240)
                        .Select(image => (Guid?)image.Guid).SingleOrDefault()),
                QuantityMultiple = link.Edge.SaleUnit.Length,
                link.Edge.SaleUnit.SaleUnitType,
                link.Priority,
                Markings = link.Markings.OrderBy(marking => marking.Marking.OrderByCol)
                    .Select(marking => new PropertyDto(marking.MarkingId, marking.Marking.Name)).ToArray(),
                ClientComments = link.Edge.Comments.Where(comment => comment.IsForClient)
                    .OrderBy(comment => comment.Id).Select(comment => comment.Text).ToArray()
            })
            .ToArrayAsync(ct);

        var colors = await RelationMarkingColors.LoadAsync(dbContext, ct);
        var vekLinks = links.Where(link => link.Markings.Any(marking => marking.Name == CuttingEdgeSelection.VekMarkingName))
            .ToArray();
        var options = CuttingEdgeSelection.GetOptions(vekLinks
            .Select(link => new LinkedEdge(link.Thickness, link.IsStockItem, link.Markings)).ToArray(), colors);
        var cuttingThicknesses = vekLinks.ToDictionary(link => link.Id,
            link => options.SingleOrDefault(option => option.EdgeThickness == link.Thickness)?.CuttingThickness);

        var edges = links.Select(link => new CuttingMaterialEdgeDto(link.Id,
            EdgeNameHelper.GetFullName(link.Name, link.SizeName, link.IsStockItem,
                link.SupplierName, link.IncludeSupplierInEdgeName), link.Name, link.Article, link.Price,
            link.Thickness, cuttingThicknesses.GetValueOrDefault(link.Id), link.Width, link.Manufacturer, link.IsStockItem, link.Images,
            link.QuantityMultiple, link.SaleUnitType, link.Priority, link.Markings,
            colors.GetColor(link.Markings), link.ClientComments)).ToArray();

        var clientComments = await dbContext.MaterialComments.AsNoTracking()
            .Where(comment => comment.IsForClient
                && (comment.MaterialId == material.Id || comment.ArchivedMaterialId == material.Id))
            .OrderBy(comment => comment.Id)
            .Select(comment => comment.Text)
            .ToArrayAsync(ct);

        return new GetCuttingMaterialQueryResult(material.Id,
            MaterialNameHelper.GetFullName(material.Name, material.MaterialTypeName, material.Thickness,
                material.Height, material.Width, material.ManufacturerName),
            material.AllowSecondItemInOrder, material.ExternalLink, edges, clientComments, material.InStock, material.IsSupplierPrice);
    }
}