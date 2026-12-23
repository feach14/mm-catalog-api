using Catalog.Api.Features.Materials.ForAdmin.Dto;
using Catalog.Api.Infrastructure.Ordering;
using Catalog.Api.Services.History;
using Catalog.Database;
using Catalog.Database.Entities;
using Catalog.Database.Enums;
using Catalog.Database.Search;
using Core.CQRS;

namespace Catalog.Api.Features.Materials.ForAdmin;

public sealed record CreateMaterialCommand(CreateMaterialModel Material)
    : ICommand<CreateMaterialCommandResult>;

public sealed record CreateMaterialModel : MaterialModel;

public sealed class CreateMaterialModelValidator : AbstractValidator<CreateMaterialModel>
{
    public CreateMaterialModelValidator(CatalogDbContext dbContext, IHttpContextAccessor httpContextAccessor)
    {
        Include(new MaterialModelValidator(dbContext, httpContextAccessor));

        RuleFor(x => x.Image)
            .MustAsync(async (imageGuid, ct) =>
                await dbContext.ImageCache.AnyAsync(image => image.Guid == imageGuid && image.ImageType == MaterialImageTypeEnum.Original, ct))
            .When(x => x.Image is not null)
            .WithMessage("Оригинальное изображение с указанным GUID не найдено или имеет другое назначение");
        RuleFor(x => x.Thumbnail240)
            .MustAsync(async (imageGuid, ct) =>
                await dbContext.ImageCache.AnyAsync(image => image.Guid == imageGuid && image.ImageType == MaterialImageTypeEnum.Thumbnail240, ct))
            .When(x => x.Thumbnail240 is not null)
            .WithMessage("Миниатюра 240 с указанным GUID не найдена или имеет другое назначение");
        RuleFor(x => x.Thumbnail480)
            .MustAsync(async (imageGuid, ct) =>
                await dbContext.ImageCache.AnyAsync(image => image.Guid == imageGuid && image.ImageType == MaterialImageTypeEnum.Thumbnail480, ct))
            .When(x => x.Thumbnail480 is not null)
            .WithMessage("Миниатюра 480 с указанным GUID не найдена или имеет другое назначение");
    }
}

public sealed record CreateMaterialCommandResult([property: Description("Id материала")] int Id);

public class CreateMaterialCommandHandler(
    CatalogDbContext dbContext,
    ICatalogHistoryWriter historyWriter,
    TimeProvider timeProvider)
    : ICommandHandler<CreateMaterialCommand, CreateMaterialCommandResult>
{
    public async Task<CreateMaterialCommandResult> Handle(CreateMaterialCommand command, CancellationToken ct)
    {
        return await CatalogOrderTransaction.Run(dbContext, async () =>
        {
            var maxOrderByCol = await dbContext.Materials.MaxAsync(x => (int?)x.OrderByCol, ct) ?? 0;
            if (maxOrderByCol == int.MaxValue)
                throw new BadHttpRequestException("Достигнут предел порядка материалов. Упорядочьте существующие записи перед добавлением.");

            var material = new Material
            {
                CategoryId = command.Material.CategoryId,
                MaterialSheetSizeId = command.Material.SheetSizeId,
                MaterialManufacturerId = command.Material.ManufacturerId,
                MaterialTypeId = command.Material.MaterialTypeId,
                Article = command.Material.Article,
                Name = command.Material.Name,
                MaterialThicknessId = command.Material.ThicknessId,
                Count = command.Material.Count,
                CommentOnMaterialIsRequired = command.Material.CommentOnMaterialIsRequired,
                AllowSecondItemInOrder = command.Material.AllowSecondItemInOrder,
                ExternalLink = command.Material.ExternalLink,
                Price = command.Material.Price,
                PricesChangedAt = timeProvider.GetUtcNow(),
                StroydvorEnabled = command.Material.StroydvorEnabled,
                StroydvorProductId = command.Material.StroydvorProductId,
                HideInLk = command.Material.HideInLk,
                HideOnSite = command.Material.HideOnSite,
                HidePriceOnSite = command.Material.HidePriceOnSite,
                CountTypeEnum = command.Material.CountTypeEnum,
                OrderByCol = maxOrderByCol + 1
            };

            await dbContext.Materials.AddAsync(material, ct);
            await MaterialSearchTextHelper.UpdateAsync(dbContext, [material], ct);
            await MaterialArticle.SaveChangesAsync(dbContext, ct);

            Guid?[] images = [command.Material.Image, command.Material.Thumbnail480, command.Material.Thumbnail240];
            foreach (var imageGuid in images.Where(x => x != null))
            {
                var fileFromImgCache = await dbContext.ImageCache.SingleAsync(x => x.Guid == imageGuid, ct);
                await dbContext.MaterialImages.AddAsync(new MaterialImage
                {
                    Data = fileFromImgCache.Data,
                    Guid = fileFromImgCache.Guid,
                    MaterialId = material.Id,
                    ContentType = fileFromImgCache.ContentType,
                    ImageType = fileFromImgCache.ImageType,
                    IsNearWhite = fileFromImgCache.IsNearWhite
                }, ct);

                dbContext.ImageCache.RemoveRange(fileFromImgCache);
            }

            historyWriter.Add(
                CatalogHistoryActionTypeEnum.Create,
                CatalogHistoryEntityTypeEnum.Material,
                material.Id,
                $"Создан материал #{material.Id} «{material.Name}»: "
                + $"артикул {material.Article}, "
                + $"категория #{material.CategoryId}, "
                + $"производитель #{material.MaterialManufacturerId}, тип материала #{material.MaterialTypeId}, "
                + $"размер #{material.MaterialSheetSizeId}, "
                + $"толщина #{material.MaterialThicknessId}, "
                + $"количество {material.Count}, "
                + $"цена {material.Price}, "
                + $"связь со Стройдвором включена: {material.StroydvorEnabled}, "
                + $"скрыт в ЛК: {material.HideInLk}, "
                + $"скрыт на сайте: {material.HideOnSite}, цена скрыта на сайте: {material.HidePriceOnSite}, "
                + $"изображения {string.Join(';', images.Select(x => $"{(x?.ToString() ?? "нет")}"))}.");

            await dbContext.SaveChangesAsync(ct);

            return new CreateMaterialCommandResult(material.Id);
        }, ct);
    }
}