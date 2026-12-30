using Catalog.Api.Services.History;
using Catalog.Database;
using Catalog.Database.Enums;
using Core.CQRS;

namespace Catalog.Api.Features.Relations.ColorRules;

public sealed record DeleteRelationColorRuleCommand(int Id) : ICommand<DeleteRelationColorRuleCommandResult>;

public sealed record DeleteRelationColorRuleCommandResult([property: Description("Успех операции")] bool Success);

public sealed class DeleteRelationColorRuleCommandHandler(CatalogDbContext dbContext, ICatalogHistoryWriter historyWriter)
    : ICommandHandler<DeleteRelationColorRuleCommand, DeleteRelationColorRuleCommandResult>
{
    public async Task<DeleteRelationColorRuleCommandResult> Handle(DeleteRelationColorRuleCommand command, CancellationToken ct)
    {
        var rule = await dbContext.RelationColorRules.SingleOrDefaultAsync(x => x.Id == command.Id, ct)
            ?? throw new BadHttpRequestException("Правило цветовой индикации не найдено.");
        dbContext.RelationColorRules.Remove(rule);
        historyWriter.Add(CatalogHistoryActionTypeEnum.Delete, CatalogHistoryEntityTypeEnum.RelationColorRule, rule.Id,
            $"Удалено правило цветовой индикации #{rule.Id} для маркировок [{rule.MarkingKey}], цвет {rule.Color}.");
        await dbContext.SaveChangesAsync(ct);
        return new DeleteRelationColorRuleCommandResult(true);
    }
}