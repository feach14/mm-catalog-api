using Catalog.Database;

namespace Catalog.Api.Features.Relations.Markings.Dto;

[Description("Параметры маркировки")]
public sealed record RelationMarkingModel(
    [property: Description("Название")] string Name,
    [property: Description("Описание")] string? Description = null);

public sealed class RelationMarkingModelValidator : AbstractValidator<RelationMarkingModel>
{
    public RelationMarkingModelValidator(CatalogDbContext dbContext, IHttpContextAccessor httpContextAccessor)
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Не указано название маркировки")
            .MaximumLength(100).WithMessage("Название не должно быть длиннее 100 символов")
            .MustAsync(async (name, ct) =>
            {
                string? routeId = httpContextAccessor.HttpContext?.Request.RouteValues["id"]?.ToString();
                _ = int.TryParse(routeId, out int id);
                string normalizedName = name.Trim().ToLowerInvariant();
                return !await dbContext.RelationMarkings.AsNoTracking().AnyAsync(
                    x => x.Id != id && EF.Property<string>(x, "NormalizedName") == normalizedName, ct);
            }).WithMessage("Запись с таким названием уже существует.")
            .MustAsync(async (name, ct) =>
            {
                if (ClientRelationMarkings.IsVisible(name) ||
                    !int.TryParse(httpContextAccessor.HttpContext?.Request.RouteValues["id"]?.ToString(), out int id))
                    return true;

                return !await dbContext.RelationColorRuleMarkings.AsNoTracking().AnyAsync(x => x.MarkingId == id, ct);
            }).WithMessage("Нельзя сделать служебной маркировку, которая используется в цветовой индикации связей.");

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("Описание не должно быть длиннее 2000 символов");
    }
}