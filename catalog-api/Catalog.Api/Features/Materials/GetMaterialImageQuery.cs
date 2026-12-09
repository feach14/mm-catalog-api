using Catalog.Database;
using Catalog.Database.Entities;
using Core.CQRS;
using Microsoft.Extensions.Caching.Memory;

namespace Catalog.Api.Features.Materials;

public sealed record GetMaterialImageQuery(Guid FileGuid) : IQuery<GetMaterialImageQueryResult>;

public sealed record GetMaterialImageQueryResult(byte[] Data, string ContentType);

public class GetMaterialImageQueryHandler(CatalogDbContext dbContext, IMemoryCache memoryCache) : IQueryHandler<GetMaterialImageQuery, GetMaterialImageQueryResult>
{
    public async Task<GetMaterialImageQueryResult> Handle(GetMaterialImageQuery query, CancellationToken ct)
    {
        var imageFromMemory = memoryCache.Get<ImageCache>(query.FileGuid);
        if (imageFromMemory is not null)
            return new GetMaterialImageQueryResult(imageFromMemory.Data, imageFromMemory.ContentType);

        var cachedFile = await dbContext.ImageCache.AsNoTracking()
            .Where(x => x.Guid == query.FileGuid)
            .FirstOrDefaultAsync(ct);
        if (cachedFile is not null)
        {
            memoryCache.Set(query.FileGuid, cachedFile);
            return new GetMaterialImageQueryResult(cachedFile.Data, cachedFile.ContentType);
        }

        var image = await dbContext.MaterialImages.AsNoTracking()
            .Where(x => x.Guid == query.FileGuid)
            .Select(x => new { x.Data, x.Guid, x.ContentType, x.ImageType, x.IsNearWhite })
            .FirstOrDefaultAsync(ct);

        if (image is null)
            throw new BadHttpRequestException($"Файл не найден. fileGuid={query.FileGuid}");

        memoryCache.Set(query.FileGuid, new ImageCache
        {
            Data = image.Data,
            Guid = image.Guid,
            ContentType = image.ContentType,
            FileName = image.Guid.ToString(),
            ImageType = image.ImageType,
            IsNearWhite = image.IsNearWhite
        });

        return new GetMaterialImageQueryResult(image.Data, image.ContentType);
    }
}