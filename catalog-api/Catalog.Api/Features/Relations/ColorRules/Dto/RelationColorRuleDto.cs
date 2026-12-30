namespace Catalog.Api.Features.Relations.ColorRules.Dto;

[Description("Правило цветовой индикации связей")]
public sealed record RelationColorRuleDto(
    [property: Description("Id")] int Id,
    [property: Description("Id маркировок")] int[] MarkingIds,
    [property: Description("Цвет в формате #RRGGBB")] string Color,
    [property: Description("Порядок сортировки")] int OrderByCol);