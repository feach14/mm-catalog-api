using Catalog.Api.Features.Materials.Helpers;
using Catalog.Database;
using Catalog.Database.Enums;
using Core.CQRS;

namespace Catalog.Api.Features.PricePercentages;

public sealed record UpdatePricePercentageModel(
    [property: Description("Значение в процентах"), JsonRequired] int Value);

public sealed class UpdatePricePercentageModelValidator : AbstractValidator<UpdatePricePercentageModel>
{
    public UpdatePricePercentageModelValidator(CatalogDbContext dbContext, IHttpContextAccessor httpContextAccessor)
    {
        RuleFor(model => model.Value)
            .Cascade(CascadeMode.Stop)
            .GreaterThanOrEqualTo(0).WithMessage("Процент не может быть отрицательным.")
            .MustAsync(async (_, ct) =>
            {
                var key = httpContextAccessor.HttpContext?.Request.RouteValues["key"] as string;
                return await dbContext.PricePercentages.AsNoTracking().AnyAsync(percentage => percentage.Key == key, ct);
            }).WithMessage("Процент для цен не найден.");
    }
}

public sealed record UpdatePricePercentageCommand(string Key, UpdatePricePercentageModel Model) : ICommand<UpdatePricePercentageCommandResult>;

public sealed record UpdatePricePercentageCommandResult(
    [property: Description("Успех операции")] bool Success);

public sealed class UpdatePricePercentageCommandHandler(CatalogDbContext dbContext, TimeProvider timeProvider)
    : ICommandHandler<UpdatePricePercentageCommand, UpdatePricePercentageCommandResult>
{
    public async Task<UpdatePricePercentageCommandResult> Handle(UpdatePricePercentageCommand command, CancellationToken ct)
    {
        var percentage = await dbContext.PricePercentages.AsNoTracking().SingleAsync(x => x.Key == command.Key, ct);
        if (percentage.Value == command.Model.Value)
            return new UpdatePricePercentageCommandResult(true);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
        var updated = await dbContext.PricePercentages.Where(x => x.Id == percentage.Id && x.Value == percentage.Value)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Value, command.Model.Value), ct);
        if (updated == 0)
            throw new BadHttpRequestException("Процент уже изменён. Обновите данные и повторите сохранение.");

        if (percentage.AppliesTo == PricePercentageTargetEnum.MATERIAL)
        {
            var oldMultiplier = MaterialClientPricePercentages.Multiplier(percentage.Value);
            var newMultiplier = MaterialClientPricePercentages.Multiplier(command.Model.Value);
            var changedAt = timeProvider.GetUtcNow();
            // PostgreSQL округляет numeric на середине от нуля, как и GetPrices.
            await dbContext.Materials
                .Select(x => new { Material = x, BasePrice = x.StroydvorPrice > 0 ? x.StroydvorPrice : x.Price })
                .Where(x => Math.Round(x.BasePrice * oldMultiplier) != Math.Round(x.BasePrice * newMultiplier))
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Material.PricesChangedAt, changedAt), ct);
        }
        await transaction.CommitAsync(ct);
        return new UpdatePricePercentageCommandResult(true);
    }
}