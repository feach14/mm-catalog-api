using Catalog.Api.Features.Materials.Dto;
using Catalog.Database;

namespace Catalog.Api.Features.Relations;

internal sealed class RelationMarkingColors
{
    private sealed record Rule(string Color, int[] MarkingIds);

    private readonly Rule[] _rules;

    private RelationMarkingColors(Rule[] rules) => _rules = rules;

    public static async Task<RelationMarkingColors> LoadAsync(CatalogDbContext dbContext, CancellationToken ct)
    {
        var rules = await dbContext.RelationColorRules.AsNoTracking()
            .OrderBy(rule => rule.OrderByCol)
            .Select(rule => new Rule(rule.Color, rule.Markings.Select(marking => marking.Id).ToArray()))
            .ToArrayAsync(ct);

        return new RelationMarkingColors(rules);
    }

    public string? GetColor(PropertyDto[] markings)
    {
        if (_rules.Length == 0 || markings.Length == 0)
            return null;

        var clientIds = markings.Where(marking => ClientRelationMarkings.IsVisible(marking.Name))
            .Select(marking => marking.Id).ToHashSet();

        // Первое подходящее правило имеет приоритет даже перед более полным совпадением ниже.
        foreach (var rule in _rules)
        {
            if (rule.MarkingIds.Length > 0 && rule.MarkingIds.Length <= clientIds.Count && rule.MarkingIds.All(clientIds.Contains))
                return rule.Color;
        }

        return null;
    }
}