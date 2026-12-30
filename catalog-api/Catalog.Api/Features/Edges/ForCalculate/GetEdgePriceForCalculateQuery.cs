using Catalog.Api.Features.Edges.Dto;
using Catalog.Api.Features.Edges.Helpers;
using Catalog.Api.Features.Materials.Helpers;
using Catalog.Database;
using Catalog.Database.Enums;
using Core.CQRS;

namespace Catalog.Api.Features.Edges.ForCalculate;

[Description("Параметры стоимости кромки")]
public sealed record GetEdgePriceForCalculateQuery(
    [property: Description("Id материала")] int MaterialId,
    [property: Description("Толщина кромки, мм")] decimal Thickness,
    [property: Description("Подбор с маркировкой «Век ЛК»")] bool ForVek = false)
    : IQuery<GetEdgePriceForCalculateQueryResult>;

public sealed class GetEdgePriceForCalculateQueryValidator : AbstractValidator<GetEdgePriceForCalculateQuery>
{
    public GetEdgePriceForCalculateQueryValidator(CatalogDbContext dbContext)
    {
        RuleFor(x => x.MaterialId)
            .Cascade(CascadeMode.Stop)
            .GreaterThan(0).WithMessage("Id материала должен быть больше нуля")
            .MustAsync(async (id, ct) => await dbContext.Materials.AsNoTracking().Where(x => x.Id == id).Select(x => x.Id)
                .Concat(dbContext.ArchivedMaterials.AsNoTracking().Where(x => x.Id == id).Select(x => x.Id))
                .AnyAsync(ct))
            .WithMessage("Материал не найден");
        RuleFor(x => x.Thickness)
            .GreaterThan(0).WithMessage("Толщина кромки должна быть больше нуля");
    }
}

[Description("Стоимость кромки")]
public sealed record GetEdgePriceForCalculateQueryResult(
    [property: Description("Стоимость: за метр для Meter, за бухту для Roll, руб.")] decimal Price,
    [property: Description("Артикул")] string Article,
    [property: Description("Название")] string Name,
    [property: Description("Длина бухты или кратность отреза в метрах")] decimal QuantityMultiple,
    [property: Description("Тип: Meter — погонный метр, Roll — бухта"), JsonConverter(typeof(StrictStringEnumConverter))] EdgeSaleUnitTypeEnum SaleUnitType,
    [property: Description("Комментарии для клиента")] string[] ClientComments,
    [property: Description("Цены для клиентов")] EdgeClientPricesDto ClientPrices);

public sealed class GetEdgePriceForCalculateQueryHandler(
    CatalogDbContext dbContext,
    ILogger<GetEdgePriceForCalculateQueryHandler> logger)
    : IQueryHandler<GetEdgePriceForCalculateQuery, GetEdgePriceForCalculateQueryResult>
{
    public async Task<GetEdgePriceForCalculateQueryResult> Handle(GetEdgePriceForCalculateQuery query, CancellationToken ct)
    {
        var thicknesses = CuttingEdgeSelection.MatchingThicknesses(query.Thickness);
        var matches = await dbContext.MaterialEdgeLinks.AsNoTracking()
            .Where(link => link.OwnerMaterialId == query.MaterialId
                           && thicknesses.Contains(link.Edge.Size.Thickness)
                           && (!query.ForVek || link.Markings.Any(marking =>
                               marking.Marking.Name == CuttingEdgeSelection.VekMarkingName)))
            .Select(link => new
            {
                Price = link.Edge.StroydvorPrice > 0 ? link.Edge.StroydvorPrice : link.Edge.Price,
                link.Edge.Article,
                link.Edge.Name,
                SizeName = link.Edge.Size.Name,
                SupplierName = link.Edge.Supplier.Name,
                IncludeSupplierInEdgeName = link.Edge.Supplier.IncludeInEdgeName,
                link.Edge.IsStockItem,
                QuantityMultiple = link.Edge.SaleUnit.Length,
                link.Edge.SaleUnit.SaleUnitType,
                ClientComments = link.Edge.Comments.Where(comment => comment.IsForClient)
                    .OrderBy(comment => comment.Id).Select(comment => comment.Text).ToArray()
            })
            .Take(2)
            .ToArrayAsync(ct);

        if (matches.Length != 1)
        {
            var material = await dbContext.Materials.AsNoTracking()
                .Where(x => x.Id == query.MaterialId)
                .Select(x => new
                {
                    x.Name,
                    MaterialTypeName = x.MaterialType.Name,
                    Thickness = x.MaterialThickness.Value,
                    x.MaterialSheetSize.Height,
                    x.MaterialSheetSize.Width,
                    ManufacturerName = x.MaterialManufacturer.Name
                })
                .Concat(dbContext.ArchivedMaterials.AsNoTracking()
                    .Where(x => x.Id == query.MaterialId)
                    .Select(x => new
                    {
                        x.Name,
                        MaterialTypeName = x.MaterialType.Name,
                        Thickness = x.MaterialThickness.Value,
                        x.MaterialSheetSize.Height,
                        x.MaterialSheetSize.Width,
                        ManufacturerName = x.MaterialManufacturer.Name
                    }))
                .SingleAsync(ct);
            var materialName = MaterialNameHelper.GetFullName(material.Name, material.MaterialTypeName,
                material.Thickness, material.Height, material.Width, material.ManufacturerName);
            var markingDescription = query.ForVek ? $" с маркировкой «{CuttingEdgeSelection.VekMarkingName}»" : string.Empty;

            if (matches.Length == 0)
            {
                logger.LogError(
                    "Для материала #{MaterialId} «{MaterialName}» недоступна кромка толщиной {Thickness} мм. " +
                    "Требуемая маркировка: «{MarkingName}»; подбор для ВЕК: {ForVek}.",
                    query.MaterialId, materialName, query.Thickness,
                    query.ForVek ? CuttingEdgeSelection.VekMarkingName : "без ограничения по маркировке", query.ForVek);
                throw new BadHttpRequestException($"Для материала #{query.MaterialId} «{materialName}» недоступна кромка толщиной {query.Thickness} мм{markingDescription}. Выберите другую толщину кромки");
            }

            logger.LogError(
                "Для материала #{MaterialId} «{MaterialName}» найдено несколько кромок толщиной {Thickness} мм. " +
                "Требуемая маркировка: «{MarkingName}»; подбор для ВЕК: {ForVek}.",
                query.MaterialId, materialName, query.Thickness,
                query.ForVek ? CuttingEdgeSelection.VekMarkingName : "без ограничения по маркировке", query.ForVek);
            throw new BadHttpRequestException($"Для материала #{query.MaterialId} «{materialName}» найдено несколько кромок толщиной {query.Thickness} мм{markingDescription}. Оставьте одну подходящую связь");
        }

        var percentageValues = await dbContext.PricePercentages.AsNoTracking()
            .Where(percentage => percentage.AppliesTo == PricePercentageTargetEnum.EDGE)
            .ToDictionaryAsync(percentage => percentage.Key, percentage => percentage.Value, ct);
        var percentages = EdgeClientPricePercentages.From(percentageValues);
        var clientPrices = percentages.GetPrices(query.Thickness, matches[0].Price, 0)
            ?? throw new BadHttpRequestException($"Не задана наценка для кромки толщиной {query.Thickness} мм.");
        return new GetEdgePriceForCalculateQueryResult(matches[0].Price, matches[0].Article,
            EdgeNameHelper.GetFullName(matches[0].Name, matches[0].SizeName, matches[0].IsStockItem,
                matches[0].SupplierName, matches[0].IncludeSupplierInEdgeName),
            matches[0].QuantityMultiple, matches[0].SaleUnitType, matches[0].ClientComments, clientPrices);
    }
}