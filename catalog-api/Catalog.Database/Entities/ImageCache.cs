using Catalog.Database.Enums;

#pragma warning disable CS8618 // Properties are populated by EF

namespace Catalog.Database.Entities;

public sealed record ImageCache
{
    public required Guid Guid { get; init; }
    public required string FileName { get; init; }
    public required string ContentType { get; init; }
    public required byte[] Data { get; init; }
    public required MaterialImageTypeEnum ImageType { get; init; }
    public required bool IsNearWhite { get; init; }
}