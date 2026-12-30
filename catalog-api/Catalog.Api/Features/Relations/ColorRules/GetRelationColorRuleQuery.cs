using Catalog.Api.Features.Relations.ColorRules.Dto;
using Catalog.Database;
using Core.CQRS;

namespace Catalog.Api.Features.Relations.ColorRules;

public sealed record GetRelationColorRuleQuery(int Id) : IQuery<RelationColorRuleDto>;

public sealed class GetRelationColorRuleQueryHandler(CatalogDbContext dbContext)
    : IQueryHandler<GetRelationColorRuleQuery, RelationColorRuleDto>
{
    public async Task<RelationColorRuleDto> Handle(GetRelationColorRuleQuery query, CancellationToken ct) =>
        await dbContext.RelationColorRules.AsNoTracking()
            .Where(x => x.Id == query.Id)
            .Select(x => new RelationColorRuleDto(x.Id,
                x.Markings.OrderBy(marking => marking.OrderByCol).Select(marking => marking.Id).ToArray(), x.Color, x.OrderByCol))
            .SingleOrDefaultAsync(ct)
        ?? throw new BadHttpRequestException("Правило цветовой индикации не найдено.");
}