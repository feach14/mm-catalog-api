using Catalog.Database;
using Catalog.Database.Entities;
using Npgsql;

namespace Catalog.Api.Features.Relations.ColorRules;

internal static class RelationColorRuleChanges
{
    internal const string DuplicateMessage = "Для такого набора маркировок уже задан цвет.";

    internal static async Task SetMarkingsAsync(CatalogDbContext dbContext, RelationColorRule rule, int[] ids, CancellationToken ct)
    {
        var markings = await dbContext.RelationMarkings.Where(x => ids.Contains(x.Id)).ToListAsync(ct);
        if (markings.Count != ids.Length || markings.Any(x => !ClientRelationMarkings.IsVisible(x.Name)))
            throw new BadHttpRequestException("Список маркировок изменился. Обновите страницу.");
        rule.SetMarkings(markings);
    }

    internal static async Task SaveChangesAsync(CatalogDbContext dbContext, CancellationToken ct)
    {
        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        // Другой администратор мог сохранить тот же набор после проверки модели.
        catch (DbUpdateException error) when (error.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ix_relation_color_rules_marking_key"
        })
        {
            throw new BadHttpRequestException(DuplicateMessage);
        }
    }
}