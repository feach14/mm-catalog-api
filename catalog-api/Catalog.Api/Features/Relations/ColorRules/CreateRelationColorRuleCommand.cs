using Catalog.Api.Features.Relations.ColorRules.Dto;
using Catalog.Api.Infrastructure.Ordering;
using Catalog.Api.Services.History;
using Catalog.Database;
using Catalog.Database.Entities;
using Catalog.Database.Enums;
using Core.CQRS;

namespace Catalog.Api.Features.Relations.ColorRules;

public sealed record CreateRelationColorRuleCommand(RelationColorRuleModel Model) : ICommand<CreateRelationColorRuleCommandResult>;

public sealed record CreateRelationColorRuleCommandResult([property: Description("Id")] int Id);

public sealed class CreateRelationColorRuleCommandHandler(CatalogDbContext dbContext, ICatalogHistoryWriter historyWriter)
    : ICommandHandler<CreateRelationColorRuleCommand, CreateRelationColorRuleCommandResult>
{
    public Task<CreateRelationColorRuleCommandResult> Handle(CreateRelationColorRuleCommand command, CancellationToken ct) =>
        CatalogOrderTransaction.Run(dbContext, async () =>
        {
            var lastOrder = await dbContext.RelationColorRules.AsNoTracking().MaxAsync(x => (int?)x.OrderByCol, ct) ?? 0;
            if (lastOrder == int.MaxValue)
                throw new BadHttpRequestException("Достигнут предел порядка правил цветовой индикации.");

            var rule = new RelationColorRule { Color = command.Model.Color.ToUpperInvariant(), OrderByCol = lastOrder + 1 };
            await RelationColorRuleChanges.SetMarkingsAsync(dbContext, rule, command.Model.MarkingIds, ct);
            dbContext.RelationColorRules.Add(rule);
            await RelationColorRuleChanges.SaveChangesAsync(dbContext, ct);

            historyWriter.Add(CatalogHistoryActionTypeEnum.Create, CatalogHistoryEntityTypeEnum.RelationColorRule, rule.Id,
                $"Создано правило цветовой индикации #{rule.Id} для маркировок [{rule.MarkingKey}], цвет {rule.Color}.");
            await dbContext.SaveChangesAsync(ct);
            return new CreateRelationColorRuleCommandResult(rule.Id);
        }, ct);
}