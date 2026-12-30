namespace Catalog.Api.Features.Edges.Dto;

public sealed record PublicEdgeImagesDto(
    [property: Description("GUID оригинала")] Guid? Original,
    [property: Description("GUID миниатюры")] Guid? Thumbnail240);