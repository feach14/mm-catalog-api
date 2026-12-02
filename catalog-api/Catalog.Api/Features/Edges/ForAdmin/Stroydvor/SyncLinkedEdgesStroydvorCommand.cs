using Catalog.Api.Features.Edges.Helpers;
using Catalog.Database;
using Core.CQRS;

namespace Catalog.Api.Features.Edges.ForAdmin.Stroydvor;

public sealed record SyncLinkedEdgesStroydvorCommand : ICommand<SyncLinkedEdgesStroydvorCommandResult>;

public sealed record SyncLinkedEdgesStroydvorCommandResult(
    [property: Description("Всего связанных кромок")] int Total,
    [property: Description("Успешно синхронизировано")] int Succeeded,
    [property: Description("Не удалось синхронизировать")] int Failed);

public sealed class SyncLinkedEdgesStroydvorCommandHandler(
    CatalogDbContext dbContext,
    IServiceScopeFactory scopeFactory,
    ILogger<SyncLinkedEdgesStroydvorCommandHandler> logger)
    : ICommandHandler<SyncLinkedEdgesStroydvorCommand, SyncLinkedEdgesStroydvorCommandResult>
{
    public async Task<SyncLinkedEdgesStroydvorCommandResult> Handle(SyncLinkedEdgesStroydvorCommand command, CancellationToken ct)
    {
        var edges = await dbContext.Edges.AsNoTracking()
            .Where(x => x.StroydvorProductId > 0)
            .Select(x => new
            {
                x.Id,
                x.Name,
                SizeName = x.Size.Name,
                x.IsStockItem,
                SupplierName = x.Supplier.Name,
                x.Supplier.IncludeInEdgeName
            })
            .ToArrayAsync(ct);
        var succeeded = 0;
        var failed = 0;

        await Parallel.ForEachAsync(edges, new ParallelOptions { MaxDegreeOfParallelism = 3, CancellationToken = ct }, async (edge, token) =>
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<SyncEdgesStroydvorCommand, SyncEdgesStroydvorCommandResult>>();
            try
            {
                var result = await handler.Handle(new SyncEdgesStroydvorCommand([edge.Id]), token);
                if (result.Items[0].Success)
                    Interlocked.Increment(ref succeeded);
                else
                    Interlocked.Increment(ref failed);
            }
            catch (BadHttpRequestException error)
            {
                // An edge can be removed or its binding changed after the initial selection.
                var edgeName = EdgeNameHelper.GetFullName(edge.Name, edge.SizeName, edge.IsStockItem,
                    edge.SupplierName, edge.IncludeInEdgeName);
                logger.LogWarning(error, "Не удалось выполнить фоновую синхронизацию кромки #{EdgeId} «{EdgeName}» со Стройдвором: {SyncError}",
                    edge.Id, edgeName, error.Message);
                Interlocked.Increment(ref failed);
            }
        });

        return new SyncLinkedEdgesStroydvorCommandResult(edges.Length, succeeded, failed);
    }
}