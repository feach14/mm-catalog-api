using Catalog.Api.Infrastructure.Ordering;
using Catalog.Api.Services.History;
using Catalog.Database;
using Catalog.Database.Enums;
using Core.BaseEnums;
using Core.CQRS;

namespace Catalog.Api.Features.Relations.ColorRules;

public sealed record ChangeSortingRelationColorRuleCommand(
    [property: Description("Id")] int Id,
    [property: Description("Направление: UP — выше, DOWN — ниже"), JsonConverter(typeof(StrictStringEnumConverter))] DirectionSortEnum Direction)
    : ICommand<ChangeSortingRelationColorRuleCommandResult>;

public sealed class ChangeSortingRelationColorRuleCommandValidator : AbstractValidator<ChangeSortingRelationColorRuleCommand>
{
    public ChangeSortingRelationColorRuleCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Id правила должен быть больше нуля.");
        RuleFor(x => x.Direction).IsInEnum().WithMessage("Указано недопустимое направление сортировки.");
    }
}

public sealed record ChangeSortingRelationColorRuleCommandResult([property: Description("Успех операции")] bool Success);

public sealed class ChangeSortingRelationColorRuleCommandHandler(CatalogDbContext dbContext, ICatalogHistoryWriter historyWriter)
    : ICommandHandler<ChangeSortingRelationColorRuleCommand, ChangeSortingRelationColorRuleCommandResult>
{
    public Task<ChangeSortingRelationColorRuleCommandResult> Handle(ChangeSortingRelationColorRuleCommand command, CancellationToken ct) =>
        CatalogOrderTransaction.Run(dbContext, async () =>
        {
            var rules = await dbContext.RelationColorRules.OrderBy(x => x.OrderByCol).ToArrayAsync(ct);
            var index = Array.FindIndex(rules, rule => rule.Id == command.Id);
            if (index < 0)
                throw new BadHttpRequestException("Правило цветовой индикации не найдено.");

            var adjacentIndex = command.Direction switch
            {
                DirectionSortEnum.UP when index == 0 => throw new BadHttpRequestException("Правило уже первое в списке."),
                DirectionSortEnum.DOWN when index == rules.Length - 1 => throw new BadHttpRequestException("Правило уже последнее в списке."),
                DirectionSortEnum.UP => index - 1,
                DirectionSortEnum.DOWN => index + 1,
                _ => throw new BadHttpRequestException("Недопустимое направление сортировки.")
            };
            (rules[index], rules[adjacentIndex]) = (rules[adjacentIndex], rules[index]);
            for (var position = 0; position < rules.Length; position++)
                rules[position].OrderByCol = position + 1;

            historyWriter.Add(CatalogHistoryActionTypeEnum.Update, CatalogHistoryEntityTypeEnum.RelationColorRule, command.Id,
                $"Правило цветовой индикации #{command.Id} перемещено с позиции {index + 1} на позицию {adjacentIndex + 1}.");
            await dbContext.SaveChangesAsync(ct);
            return new ChangeSortingRelationColorRuleCommandResult(true);
        }, ct);
}