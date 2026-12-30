// ReSharper disable NotAccessedPositionalProperty.Global

using System.Security.Claims;
using Catalog.Api.Features.Edges.Dto;
using Catalog.Api.Features.Edges.Helpers;
using Catalog.Api.Features.Materials.Dto;
using Catalog.Api.Features.Materials.Helpers;
using Catalog.Api.Features.Relations;
using Catalog.Database;
using Catalog.Database.Enums;
using Core.BaseEnums;
using Core.CQRS;

namespace Catalog.Api.Features.Materials.ForVekLk;

public sealed record GetCuttingMaterialCatalogQuery : IQuery<GetCuttingMaterialCatalogQueryResult>;

public sealed record GetCuttingMaterialCatalogQueryResult(
    [property: Description("Материалы для раскроя")] CuttingMaterialCatalogItemDto[] Items,
    [property: Description("Категории материалов")] CuttingMaterialCatalogCategoryDto[] Categories);

public sealed record CuttingMaterialCatalogItemDto(
    [property: Description("Id")] int Id,
    [property: Description("Название")] string Name,
    [property: Description("Артикул")] string Article,
    [property: Description("Id категории")] int CategoryId,
    [property: Description("Количество")] int Count,
    [property: Description("GUID миниатюры: 240 пикселей, иначе 480")] Guid? Image,
    [property: Description("Центральная область миниатюры белая или близкая к белой")] bool IsNearWhite,
    [property: Description("Варианты кромок для распила")] CuttingEdgeOptionDto[] CuttingEdges,
    [property: Description("Комментарии для клиента")] string[] ClientComments,
    [property: Description("Материал есть в наличии")] bool InStock,
    [property: Description("Признак цены поставщика; true также при выключенной связи")] bool IsSupplierPrice,
    [property: Description("Цена за лист для текущего типа клиента, руб.; null, если тип клиента не определён")] decimal? Price);

public sealed record CuttingMaterialCatalogCategoryDto(
    [property: Description("Id")] int Id,
    [property: Description("Название")] string Name);

public sealed class GetCuttingMaterialCatalogQueryHandler(CatalogDbContext dbContext, IHttpContextAccessor httpContextAccessor)
    : IQueryHandler<GetCuttingMaterialCatalogQuery, GetCuttingMaterialCatalogQueryResult>
{
    public async Task<GetCuttingMaterialCatalogQueryResult> Handle(GetCuttingMaterialCatalogQuery query, CancellationToken ct)
    {
        var materials = await dbContext.Materials.AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.MaterialType)
            .Include(x => x.MaterialThickness)
            .Include(x => x.MaterialSheetSize)
            .Include(x => x.MaterialManufacturer)
            .Where(x => !x.HideInLk && !x.Category.HideInLk)
            .OrderBy(x => x.OrderByCol)
            .Select(x => new
            {
                x.Id,
                InStock = x.Count > 0 && (!x.StroydvorProductId.HasValue || x.StroydvorInStock),
                IsSupplierPrice = !x.StroydvorEnabled || x.StroydvorPrice > 0,
                Material = x,
                x.Article,
                x.CategoryId,
                CategoryName = x.Category.Name,
                CategoryOrderByCol = x.Category.OrderByCol,
                x.Count,
                LinkedEdges = dbContext.MaterialEdgeLinks.AsNoTracking()
                    .Where(link => link.OwnerMaterialId == x.Id
                        && link.Markings.Any(marking => marking.Marking.Name == CuttingEdgeSelection.VekMarkingName))
                    .Select(link => new LinkedEdge(link.Edge.Size.Thickness, link.Edge.IsStockItem,
                        link.Markings.Select(marking => new PropertyDto(marking.MarkingId, marking.Marking.Name)).ToArray())).ToArray(),
                ClientComments = x.Comments.Where(comment => comment.IsForClient).OrderBy(comment => comment.Id)
                    .Select(comment => comment.Text).ToArray(),
                Image = x.Images
                    .Where(image => image.ImageType == MaterialImageTypeEnum.Thumbnail240
                        || image.ImageType == MaterialImageTypeEnum.Thumbnail480)
                    .OrderBy(image => image.ImageType == MaterialImageTypeEnum.Thumbnail240 ? 0 : 1)
                    .ThenBy(image => image.Id)
                    .Select(image => (Guid?)image.Guid)
                    .FirstOrDefault(),
                IsNearWhite = x.Images
                    .Where(image => image.ImageType == MaterialImageTypeEnum.Thumbnail240
                        || image.ImageType == MaterialImageTypeEnum.Thumbnail480)
                    .OrderBy(image => image.ImageType == MaterialImageTypeEnum.Thumbnail240 ? 0 : 1)
                    .ThenBy(image => image.Id)
                    .Select(image => image.IsNearWhite)
                    .FirstOrDefault()
            })
            .ToArrayAsync(ct);
        var colors = await RelationMarkingColors.LoadAsync(dbContext, ct);
        var priceType = httpContextAccessor.HttpContext?.User.FindFirstValue("price_type");
        var hasClientPrice = priceType is nameof(PriceTypeEnum.CUSTOM) or nameof(PriceTypeEnum.MEBEL) or nameof(PriceTypeEnum.KEY);
        var percentages = materials.Length > 0 && hasClientPrice
            ? MaterialClientPricePercentages.From(await dbContext.PricePercentages.AsNoTracking()
                .Where(percentage => percentage.AppliesTo == PricePercentageTargetEnum.MATERIAL)
                .ToDictionaryAsync(percentage => percentage.Key, percentage => percentage.Value, ct))
            : null;
        var categoryGroups = materials
            .GroupBy(x => new { x.CategoryId, x.CategoryName, x.CategoryOrderByCol })
            .OrderBy(x => x.Key.CategoryOrderByCol)
            .ToArray();
        var items = categoryGroups.SelectMany(group => group).Select(x =>
        {
            var prices = percentages?.GetPrices(x.Material.Price, x.Material.StroydvorPrice);
            var price = priceType switch
            {
                nameof(PriceTypeEnum.CUSTOM) => prices?.PrivateClientPrice,
                nameof(PriceTypeEnum.MEBEL) => prices?.WholesaleClientPrice,
                nameof(PriceTypeEnum.KEY) => prices?.IndividualClientPrice,
                _ => null
            };
            return new CuttingMaterialCatalogItemDto(x.Id, MaterialNameHelper.GetFullName(x.Material),
                x.Article, x.CategoryId, x.Count, x.Image, x.IsNearWhite,
                CuttingEdgeSelection.GetOptions(x.LinkedEdges, colors), x.ClientComments,
                x.InStock, x.IsSupplierPrice, price);
        }).ToArray();
        var categories = categoryGroups
            .Select(x => new CuttingMaterialCatalogCategoryDto(x.Key.CategoryId, x.Key.CategoryName))
            .ToArray();

        return new GetCuttingMaterialCatalogQueryResult(items, categories);
    }
}