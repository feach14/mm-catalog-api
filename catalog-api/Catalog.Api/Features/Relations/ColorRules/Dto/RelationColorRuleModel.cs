using Catalog.Database;
using Catalog.Database.Entities;

namespace Catalog.Api.Features.Relations.ColorRules.Dto;

[Description("Параметры цветовой индикации связей")]
public sealed record RelationColorRuleModel(
    [property: Description("Id маркировок")] int[] MarkingIds,
    [property: Description("Цвет в формате #RRGGBB")] string Color);

public sealed class RelationColorRuleModelValidator : AbstractValidator<RelationColorRuleModel>
{
    public RelationColorRuleModelValidator(CatalogDbContext dbContext, IHttpContextAccessor httpContextAccessor)
    {
        RuleFor(x => x.MarkingIds)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Выберите хотя бы одну маркировку.")
            .Must(ids => ids.All(id => id > 0)).WithMessage("Выберите маркировки из доступного списка.")
            .Must(ids => ids.Distinct().Count() == ids.Length).WithMessage("Маркировки не должны повторяться.")
            .MustAsync(async (ids, ct) =>
            {
                var names = await dbContext.RelationMarkings.AsNoTracking()
                    .Where(x => ids.Contains(x.Id)).Select(x => x.Name).ToArrayAsync(ct);
                return names.Length == ids.Length && names.All(ClientRelationMarkings.IsVisible);
            }).WithMessage("Одна из маркировок недоступна для цветовой индикации.")
            .MustAsync(async (ids, ct) =>
            {
                int.TryParse(httpContextAccessor.HttpContext?.Request.RouteValues["id"]?.ToString(), out int currentId);
                var key = RelationColorRule.GetMarkingKey(ids);
                return !await dbContext.RelationColorRules.AsNoTracking().AnyAsync(x => x.Id != currentId && x.MarkingKey == key, ct);
            }).WithMessage(RelationColorRuleChanges.DuplicateMessage);

        RuleFor(x => x.Color)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Выберите цвет.")
            .Matches(@"\A#[0-9a-fA-F]{6}\z").WithMessage("Укажите цвет в формате #RRGGBB.");
    }
}