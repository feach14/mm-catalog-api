// ReSharper disable NotAccessedPositionalProperty.Global

using Catalog.Api.Features.Edges.Helpers;
using Catalog.Api.Features.Materials.Dto;
using Catalog.Api.Features.Materials.Helpers;
using Catalog.Database;
using Catalog.Database.Entities;
using Core.CQRS;

namespace Catalog.Api.Features.Materials.Public;

public sealed record GetMaterialFiltersQuery(
    [property: Description("ID категорий"), FromQuery] int[]? CategoryIds = null,
    [property: Description("ID производителей"), FromQuery] int[]? ManufacturerIds = null,
    [property: Description("ID типов материалов"), FromQuery] int[]? MaterialTypeIds = null,
    [property: Description("Толщины в миллиметрах"), FromQuery] decimal[]? Depths = null,
    [property: Description("ID толщин материалов"), FromQuery] int[]? ThicknessIds = null,
    [property: Description("Требуемые толщины кромки для распила, мм. Должны подходить все выбранные толщины"), FromQuery] decimal[]? EdgeThicknesses = null,
    [property: Description("Допустимые статусы кромки. По умолчанию для выбранных толщин подходят складские и заказные кромки"), FromQuery] EdgeAvailabilityEnum[]? EdgeAvailability = null,
    [property: Description("ID форматов листа"), FromQuery] int[]? SheetSizeIds = null,
    [property: Description("Поиск по словам в названии, артикуле и характеристиках, до 250 символов"), FromQuery] string? Search = null,
    [property: Description("Наличие с учётом количества и доступности у привязанного поставщика"), FromQuery] bool? InStock = null
) : IQuery<GetMaterialFiltersQueryResult>;

public sealed class GetMaterialFiltersQueryValidator : AbstractValidator<GetMaterialFiltersQuery>
{
    public GetMaterialFiltersQueryValidator(CatalogDbContext dbContext)
    {
        RuleFor(x => x.Search)
            .Must(search => search is null || search.Trim().Length <= 250)
            .WithMessage("Поисковая строка не должна превышать 250 символов");

        RuleFor(x => x.CategoryIds)
            .Cascade(CascadeMode.Stop)
            .Must(values => values is null || values.Length <= 100).WithMessage("Нельзя передать более 100 значений категорий")
            .Must(values => values is null || values.All(value => value > 0)).WithMessage("Id категорий должны быть положительными числами")
            .MustAsync(async (ids, ct) => await AllIdsExist(ids, dbContext.MaterialCategories.Where(x => !x.HideOnSite).Select(x => x.Id), ct))
            .WithMessage("Одна или несколько категорий не найдены");
        RuleFor(x => x.ManufacturerIds)
            .Cascade(CascadeMode.Stop)
            .Must(values => values is null || values.Length <= 100).WithMessage("Нельзя передать более 100 значений производителей")
            .Must(values => values is null || values.All(value => value > 0)).WithMessage("Id производителей должны быть положительными числами")
            .MustAsync(async (ids, ct) => await AllIdsExist(ids, dbContext.MaterialManufacturers.Select(x => x.Id), ct))
            .WithMessage("Один или несколько производителей не найдены");
        RuleFor(x => x.MaterialTypeIds)
            .Cascade(CascadeMode.Stop)
            .Must(values => values is null || values.Length <= 100).WithMessage("Нельзя передать более 100 значений типов материалов")
            .Must(values => values is null || values.All(value => value > 0)).WithMessage("Id типов материалов должны быть положительными числами")
            .MustAsync(async (ids, ct) => await AllIdsExist(ids, dbContext.MaterialTypes.Where(x => !x.HideOnSite).Select(x => x.Id), ct))
            .WithMessage("Один или несколько типов материалов не найдены");
        RuleFor(x => x.SheetSizeIds)
            .Cascade(CascadeMode.Stop)
            .Must(values => values is null || values.Length <= 100).WithMessage("Нельзя передать более 100 значений форматов листа")
            .Must(values => values is null || values.All(value => value > 0)).WithMessage("Id форматов листа должны быть положительными числами")
            .MustAsync(async (ids, ct) => await AllIdsExist(ids, dbContext.MaterialSheetSizes.Select(x => x.Id), ct))
            .WithMessage("Один или несколько форматов листа не найдены");

        RuleFor(x => x.ThicknessIds)
            .Cascade(CascadeMode.Stop)
            .Must(ids => ids is null || ids.Length <= 100).WithMessage("Нельзя передать более 100 значений толщины")
            .Must(ids => ids is null || ids.All(id => id > 0)).WithMessage("Id толщин должны быть положительными числами")
            .MustAsync(async (ids, ct) => await AllIdsExist(ids, dbContext.MaterialThicknesses.AsNoTracking().Select(x => x.Id), ct))
            .WithMessage("Одна или несколько толщин не найдены");

        RuleFor(x => x.Depths)
            .Must(values => values is null || values.Length <= 100).WithMessage("Нельзя передать более 100 значений толщины")
            .Must(values => values is null || values.All(value => value > 0)).WithMessage("Толщина должна быть положительным конечным числом");
        RuleFor(x => x.EdgeThicknesses)
            .Must(values => values is null || values.All(CuttingEdgeSelection.Thicknesses.Contains))
            .WithMessage("Для распила можно выбрать кромки толщиной 0,4, 1 или 2 мм");
        RuleForEach(x => x.EdgeAvailability).IsInEnum().WithMessage("Неизвестный статус кромки");
    }

    private static async Task<bool> AllIdsExist(int[]? ids, IQueryable<int> existingIds, CancellationToken ct)
    {
        var distinctIds = ids?.Distinct().ToArray() ?? [];
        return distinctIds.Length == 0
               || await existingIds.CountAsync(id => distinctIds.Contains(id), ct) == distinctIds.Length;
    }
}

public sealed record GetMaterialFiltersQueryResult(
    [property: Description("Категории материалов")] MaterialCategoryFilterDto[] Categories,
    [property: Description("Производители материалов")] MaterialManufacturerFilterDto[] Manufacturers,
    [property: Description("Типы материалов")] MaterialTypeFilterDto[] MaterialTypes,
    [property: Description("Толщины материалов")] MaterialDepthFilterDto[] Depths,
    [property: Description("Толщины материалов из справочника")] MaterialThicknessFilterDto[] Thicknesses,
    [property: Description("Толщины кромок для распила")] MaterialEdgeThicknessFilterDto[] EdgeThicknesses,
    [property: Description("Наличие кромок")] MaterialEdgeAvailabilityFilterDto[] EdgeAvailability,
    [property: Description("Форматы листов")] MaterialSheetSizeFilterDto[] SheetSizes,
    [property: Description("Варианты наличия")] MaterialAvailabilityFilterDto[] Availability);

public sealed record MaterialCategoryFilterDto(
    [property: Description("Id категории")] int Id,
    [property: Description("Название категории")] string Name,
    [property: Description("Количество материалов")] int Count);

public sealed record MaterialManufacturerFilterDto(
    [property: Description("Id производителя")] int Id,
    [property: Description("Название производителя")] string Name,
    [property: Description("Количество материалов")] int Count);

public sealed record MaterialTypeFilterDto(
    [property: Description("Id типа материала")] int Id,
    [property: Description("Название типа материала")] string Name,
    [property: Description("Количество материалов")] int Count);

public sealed record MaterialThicknessFilterDto(
    [property: Description("Id толщины материала")] int Id,
    [property: Description("Название толщины материала")] string Name,
    [property: Description("Толщина в миллиметрах")] decimal Value,
    [property: Description("Количество материалов")] int Count);

public sealed record MaterialDepthFilterDto(
    [property: Description("Толщина в миллиметрах")] decimal Value,
    [property: Description("Количество материалов")] int Count);

public sealed record MaterialEdgeThicknessFilterDto(
    [property: Description("Толщина кромки для распила, мм")] decimal Value,
    [property: Description("Количество материалов с учётом остальных выбранных толщин кромки")] int Count);

public sealed record MaterialEdgeAvailabilityFilterDto(
    [property: Description("Статус кромки")] EdgeAvailabilityEnum Value,
    [property: Description("Количество материалов с таким статусом для выбранных толщин кромки")] int Count);

public sealed record MaterialSheetSizeFilterDto(
    [property: Description("Id формата листа")] int Id,
    [property: Description("Название формата листа")] string Name,
    [property: Description("Высота листа в миллиметрах")] int Height,
    [property: Description("Ширина листа в миллиметрах")] int Width,
    [property: Description("Количество материалов")] int Count);

public sealed record MaterialAvailabilityFilterDto(
    [property: Description("Признак наличия материала")] bool Value,
    [property: Description("Количество материалов")] int Count);

public sealed class GetMaterialFiltersQueryHandler(CatalogDbContext dbContext)
    : IQueryHandler<GetMaterialFiltersQuery, GetMaterialFiltersQueryResult>
{
    // Endpoint возвращает связанные фасеты, а не статический набор справочников. Query содержит текущий
    // выбор пользователя, поэтому он валидируется, а счётчик каждой фасеты рассчитывается со всеми
    // активными ограничениями, кроме ограничения самой этой фасеты.
    public async Task<GetMaterialFiltersQueryResult> Handle(GetMaterialFiltersQuery query, CancellationToken ct)
    {
        var categoriesBase = BaseQuery(query, ExcludedFilterEnum.Category);
        var selectedCategoryIds = (query.CategoryIds ?? []).Distinct().ToArray();
        var categories = await dbContext.MaterialCategories
            .AsNoTracking()
            .Where(category => !category.HideOnSite
                && (
                categoriesBase.Any(material => material.CategoryId == category.Id)
                || selectedCategoryIds.Contains(category.Id)))
            .OrderBy(category => category.OrderByCol)
            .Select(category => new MaterialCategoryFilterDto(
                category.Id,
                category.Name,
                categoriesBase.Count(material => material.CategoryId == category.Id)))
            .ToArrayAsync(ct);

        var manufacturersBase = BaseQuery(query, ExcludedFilterEnum.Manufacturer);
        var selectedManufacturerIds = (query.ManufacturerIds ?? []).Distinct().ToArray();
        var manufacturers = await dbContext.MaterialManufacturers
            .AsNoTracking()
            .Where(manufacturer =>
                manufacturersBase.Any(material => material.MaterialManufacturerId == manufacturer.Id)
                || selectedManufacturerIds.Contains(manufacturer.Id))
            .OrderBy(manufacturer => manufacturer.OrderByCol)
            .Select(manufacturer => new MaterialManufacturerFilterDto(
                manufacturer.Id,
                manufacturer.Name,
                manufacturersBase.Count(material => material.MaterialManufacturerId == manufacturer.Id)))
            .ToArrayAsync(ct);

        var materialTypesBase = BaseQuery(query, ExcludedFilterEnum.MaterialType);
        var selectedMaterialTypeIds = (query.MaterialTypeIds ?? []).Distinct().ToArray();
        var materialTypes = await dbContext.MaterialTypes
            .AsNoTracking()
            .Where(materialType => !materialType.HideOnSite
                && (materialTypesBase.Any(material => material.MaterialTypeId == materialType.Id)
                    || selectedMaterialTypeIds.Contains(materialType.Id)))
            .OrderBy(materialType => materialType.OrderByCol)
            .Select(materialType => new MaterialTypeFilterDto(
                materialType.Id,
                materialType.Name,
                materialTypesBase.Count(material => material.MaterialTypeId == materialType.Id)))
            .ToArrayAsync(ct);

        var depthsBase = BaseQuery(query, ExcludedFilterEnum.Depth);
        var thicknesses = await dbContext.MaterialThicknesses.AsNoTracking()
            .Where(thickness => (query.ThicknessIds != null && query.ThicknessIds.Contains(thickness.Id))
                || depthsBase.Any(material => material.MaterialThicknessId == thickness.Id))
            .OrderBy(thickness => thickness.Value)
            .Select(thickness => new MaterialThicknessFilterDto(
                thickness.Id,
                thickness.Name,
                thickness.Value,
                depthsBase.Count(material => material.MaterialThicknessId == thickness.Id)))
            .ToArrayAsync(ct);
        var depths = await depthsBase
            .Select(material => material.MaterialThickness.Value)
            .Union(query.Depths ?? Array.Empty<decimal>())
            .OrderBy(value => value)
            .Select(value => new MaterialDepthFilterDto(
                value,
                depthsBase.Count(material => material.MaterialThickness.Value == value)))
            .ToArrayAsync(ct);

        var sheetSizesBase = BaseQuery(query, ExcludedFilterEnum.SheetSize);
        var selectedSheetSizeIds = (query.SheetSizeIds ?? []).Distinct().ToArray();
        var sheetSizes = await dbContext.MaterialSheetSizes
            .AsNoTracking()
            .Where(sheetSize =>
                (sheetSize.ShowInFilters
                 && sheetSizesBase.Any(material => material.MaterialSheetSizeId == sheetSize.Id))
                || selectedSheetSizeIds.Contains(sheetSize.Id))
            .OrderBy(sheetSize => sheetSize.OrderByCol)
            .Select(sheetSize => new MaterialSheetSizeFilterDto(
                sheetSize.Id,
                sheetSize.Name,
                sheetSize.Height,
                sheetSize.Width,
                sheetSizesBase.Count(material => material.MaterialSheetSizeId == sheetSize.Id)))
            .ToArrayAsync(ct);

        var availabilityBase = BaseQuery(query, ExcludedFilterEnum.Availability);
        var availableCount = await availabilityBase.CountAsync(
            material => material.Count > 0 && (!material.StroydvorProductId.HasValue || material.StroydvorInStock), ct);
        var unavailableCount = await availabilityBase.CountAsync(
            material => material.Count <= 0 || (material.StroydvorProductId.HasValue && !material.StroydvorInStock), ct);

        // Для трёх толщин и трёх статусов из базы возвращается не более 27 сочетаний.
        // Обе фасеты считаются по одному набору, без загрузки самих материалов.
        var profiles = await MaterialEdgeQuery.WithEdgeAvailability(dbContext, BaseQuery(query, ExcludedFilterEnum.Edges))
            .GroupBy(x => new { x.Thin, x.Medium, x.Thick })
            .Select(group => new { group.Key, Count = group.Count() })
            .ToArrayAsync(ct);
        var requiredThicknesses = query.EdgeThicknesses ?? [];
        var allowed = MaterialEdgeQuery.AllowedStatuses(query.EdgeAvailability);
        var edgeThicknesses = CuttingEdgeSelection.Thicknesses.Select(value =>
            new MaterialEdgeThicknessFilterDto(value, CountEdges([.. requiredThicknesses, value], allowed))).ToArray();
        var edgeAvailability = Enum.GetValues<EdgeAvailabilityEnum>().Select(value =>
            new MaterialEdgeAvailabilityFilterDto(value, CountEdges(requiredThicknesses, [value]))).ToArray();

        int CountEdges(decimal[] sizes, EdgeAvailabilityEnum[] statuses) =>
            profiles.Where(profile =>
            {
                var edge = profile.Key;
                if (sizes.Length == 0)
                    return statuses.Contains(edge.Thin) || statuses.Contains(edge.Medium) || statuses.Contains(edge.Thick);
                return (!sizes.Contains(0.4m) || statuses.Contains(edge.Thin))
                    && (!sizes.Contains(1m) || statuses.Contains(edge.Medium))
                    && (!sizes.Contains(2m) || statuses.Contains(edge.Thick));
            }).Sum(profile => profile.Count);

        return new GetMaterialFiltersQueryResult(
            categories,
            manufacturers,
            materialTypes,
            depths,
            thicknesses,
            edgeThicknesses,
            edgeAvailability,
            sheetSizes,
            [
                new MaterialAvailabilityFilterDto(true, availableCount),
                new MaterialAvailabilityFilterDto(false, unavailableCount)
            ]);
    }

    private IQueryable<Material> BaseQuery(GetMaterialFiltersQuery query, ExcludedFilterEnum excluded) =>
        ApplyFilters(dbContext.Materials.AsNoTracking(), query, excluded);

    private IQueryable<Material> ApplyFilters(
        IQueryable<Material> materials,
        GetMaterialFiltersQuery query,
        ExcludedFilterEnum excluded)
    {
        materials = materials.Where(x => !x.HideOnSite && !x.Category.HideOnSite && !x.MaterialType.HideOnSite);
        materials = MaterialSearchQuery.Apply(materials, query.Search);

        if (excluded != ExcludedFilterEnum.Category && query.CategoryIds is { Length: > 0 })
        {
            var ids = query.CategoryIds.Distinct().ToArray();
            materials = materials.Where(x => ids.Contains(x.CategoryId));
        }
        if (excluded != ExcludedFilterEnum.Manufacturer && query.ManufacturerIds is { Length: > 0 })
        {
            var ids = query.ManufacturerIds.Distinct().ToArray();
            materials = materials.Where(x => ids.Contains(x.MaterialManufacturerId));
        }
        if (excluded != ExcludedFilterEnum.MaterialType && query.MaterialTypeIds is { Length: > 0 })
        {
            var ids = query.MaterialTypeIds.Distinct().ToArray();
            materials = materials.Where(x => ids.Contains(x.MaterialTypeId));
        }
        if (excluded != ExcludedFilterEnum.Depth && query.ThicknessIds is { Length: > 0 })
            materials = materials.Where(x => query.ThicknessIds.Contains(x.MaterialThicknessId));

        if (excluded != ExcludedFilterEnum.Depth && query.Depths is { Length: > 0 })
        {
            var values = query.Depths.Distinct().ToArray();
            materials = materials.Where(x => values.Contains(x.MaterialThickness.Value));
        }
        if (excluded != ExcludedFilterEnum.SheetSize && query.SheetSizeIds is { Length: > 0 })
        {
            var ids = query.SheetSizeIds.Distinct().ToArray();
            materials = materials.Where(x => ids.Contains(x.MaterialSheetSizeId));
        }
        if (excluded != ExcludedFilterEnum.Availability && query.InStock.HasValue)
            materials = query.InStock.Value
                ? materials.Where(x => x.Count > 0 && (!x.StroydvorProductId.HasValue || x.StroydvorInStock))
                : materials.Where(x => x.Count <= 0 || (x.StroydvorProductId.HasValue && !x.StroydvorInStock));

        return excluded == ExcludedFilterEnum.Edges
            ? materials
            : MaterialEdgeQuery.Apply(dbContext, materials, query.EdgeThicknesses, query.EdgeAvailability);
    }

    private enum ExcludedFilterEnum
    {
        Category,
        Manufacturer,
        MaterialType,
        Depth,
        Edges,
        SheetSize,
        Availability
    }
}