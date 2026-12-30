using Catalog.Api.Features.Materials.Dto;
using Catalog.Api.Features.Relations.ColorRules.Dto;
using Catalog.Database;
using Core.CQRS;

namespace Catalog.Api.Features.Relations.ColorRules;

public sealed record GetRelationColorRulesQuery : IQuery<GetRelationColorRulesQueryResult>;

[Description("Цветовая индикация связей")]
public sealed record GetRelationColorRulesQueryResult(
    [property: Description("Правила")] RelationColorRuleDto[] Items,
    [property: Description("Доступные маркировки")] PropertyDto[] Markings);

public sealed class GetRelationColorRulesQueryHandler(CatalogDbContext dbContext)
    : IQueryHandler<GetRelationColorRulesQuery, GetRelationColorRulesQueryResult>
{
    public async Task<GetRelationColorRulesQueryResult> Handle(GetRelationColorRulesQuery query, CancellationToken ct)
    {
        var items = await dbContext.RelationColorRules.AsNoTracking()
            .OrderBy(x => x.OrderByCol)
            .Select(x => new RelationColorRuleDto(x.Id,
                x.Markings.OrderBy(marking => marking.OrderByCol).Select(marking => marking.Id).ToArray(), x.Color, x.OrderByCol))
            .ToArrayAsync(ct);
        var markings = await dbContext.RelationMarkings.AsNoTracking()
            .OrderBy(x => x.OrderByCol)
            .Select(x => new PropertyDto(x.Id, x.Name))
            .ToArrayAsync(ct);
        return new GetRelationColorRulesQueryResult(items, markings.Where(x => ClientRelationMarkings.IsVisible(x.Name)).ToArray());
    }
}