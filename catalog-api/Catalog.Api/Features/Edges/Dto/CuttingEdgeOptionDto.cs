namespace Catalog.Api.Features.Edges.Dto;

public sealed record CuttingEdgeOptionDto(
    [property: Description("Толщина в заявке на распил, мм")] decimal CuttingThickness,
    [property: Description("Фактическая толщина кромки, мм; null, если вариант недоступен")] decimal? EdgeThickness,
    [property: Description("Признак складской кромки. Если вариант недоступен, значение равно null")] bool? IsStockItem);