using Catalog.Database;
using Npgsql;

namespace Catalog.Api.Features.Materials.ForAdmin;

internal static class MaterialArticle
{
    internal const string DuplicateMessage = "Материал с таким артикулом уже существует.";

    internal static async Task<bool> IsAvailableAsync(CatalogDbContext dbContext, string article, int? currentId, CancellationToken ct)
    {
        var normalized = article.Trim().ToLowerInvariant();
        var conflicts = dbContext.Materials.AsNoTracking()
            .Where(x => EF.Property<string>(x, "NormalizedArticle") == normalized);
        if (currentId is int id)
        {
            // Архивные карточки редактируются тем же PUT. Их артикул проверяем при восстановлении.
            conflicts = conflicts.Where(x => x.Id != id && dbContext.Materials.Any(current => current.Id == id));
        }
        return !await conflicts.AnyAsync(ct);
    }

    internal static async Task SaveChangesAsync(CatalogDbContext dbContext, CancellationToken ct)
    {
        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        // Между проверкой и сохранением другой запрос может занять этот артикул.
        catch (DbUpdateException error) when (error.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ix_materials_normalized_article"
        })
        {
            throw new BadHttpRequestException(DuplicateMessage);
        }
    }
}