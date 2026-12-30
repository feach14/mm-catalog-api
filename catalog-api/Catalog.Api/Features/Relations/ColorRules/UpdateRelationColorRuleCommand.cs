using System.Data;
using Catalog.Api.Features.Relations.ColorRules.Dto;
using Catalog.Api.Services.History;
using Catalog.Database;
using Catalog.Database.Entities;
using Catalog.Database.Enums;
using Core.CQRS;
using Npgsql;

namespace Catalog.Api.Features.Relations.ColorRules;

public sealed record UpdateRelationColorRuleCommand(int Id, RelationColorRuleModel Model) : ICommand<UpdateRelationColorRuleCommandResult>;

public sealed record UpdateRelationColorRuleCommandResult([property: Description("Успех операции")] bool Success);

public sealed class UpdateRelationColorRuleCommandHandler(CatalogDbContext dbContext, ICatalogHistoryWriter historyWriter)
    : ICommandHandler<UpdateRelationColorRuleCommand, UpdateRelationColorRuleCommandResult>
{
    private const string ConflictMessage = "Правило уже изменено. Обновите список и повторите сохранение.";

    public async Task<UpdateRelationColorRuleCommandResult> Handle(UpdateRelationColorRuleCommand command, CancellationToken ct)
    {
        // Ключ набора и изменения связей должны вычисляться по одному снимку правила.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var rule = await dbContext.RelationColorRules.Include(x => x.Markings).SingleOrDefaultAsync(x => x.Id == command.Id, ct)
            ?? throw new BadHttpRequestException("Правило цветовой индикации не найдено.");
        var previousColor = rule.Color;
        var previousKey = rule.MarkingKey;
        rule.Color = command.Model.Color.ToUpperInvariant();
        if (previousKey != RelationColorRule.GetMarkingKey(command.Model.MarkingIds))
            await RelationColorRuleChanges.SetMarkingsAsync(dbContext, rule, command.Model.MarkingIds, ct);
        else if (previousColor == rule.Color)
            return new UpdateRelationColorRuleCommandResult(true);

        historyWriter.Add(CatalogHistoryActionTypeEnum.Update, CatalogHistoryEntityTypeEnum.RelationColorRule, rule.Id,
            $"Изменено правило цветовой индикации #{rule.Id} с [{previousKey}] {previousColor} на [{rule.MarkingKey}] {rule.Color}.");
        try
        {
            await RelationColorRuleChanges.SaveChangesAsync(dbContext, ct);
            await transaction.CommitAsync(ct);
        }
        // Параллельная запись могла изменить правило или общую строку его маркировок.
        catch (DbUpdateException error) when (error is DbUpdateConcurrencyException ||
            error.InnerException is PostgresException postgres && IsWriteConflict(postgres))
        {
            throw new BadHttpRequestException(ConflictMessage);
        }
        catch (PostgresException error) when (IsWriteConflict(error))
        {
            throw new BadHttpRequestException(ConflictMessage);
        }
        return new UpdateRelationColorRuleCommandResult(true);
    }

    private static bool IsWriteConflict(PostgresException error) =>
        error.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected
        || error is { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_relation_color_rule_markings_rule_id_marking_id" };
}