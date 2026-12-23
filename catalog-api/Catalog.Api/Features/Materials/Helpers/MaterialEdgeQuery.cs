using Catalog.Api.Features.Edges.Helpers;
using Catalog.Api.Features.Materials.Dto;
using Catalog.Database;
using Catalog.Database.Entities;

namespace Catalog.Api.Features.Materials.Helpers;

internal static class MaterialEdgeQuery
{
    public static IQueryable<Material> Apply(CatalogDbContext dbContext, IQueryable<Material> materials,
        decimal[]? thicknesses, EdgeAvailabilityEnum[]? availability)
    {
        if (thicknesses is not { Length: > 0 } && availability is not { Length: > 0 })
            return materials;

        var allowed = AllowedStatuses(availability);
        var profiles = WithEdgeAvailability(dbContext, materials);
        if (thicknesses is not { Length: > 0 })
            return profiles.Where(x => allowed.Contains(x.Thin) || allowed.Contains(x.Medium) || allowed.Contains(x.Thick))
                .Select(x => x.Material);

        if (thicknesses.Contains(0.4m))
            profiles = profiles.Where(x => allowed.Contains(x.Thin));
        if (thicknesses.Contains(1m))
            profiles = profiles.Where(x => allowed.Contains(x.Medium));
        if (thicknesses.Contains(2m))
            profiles = profiles.Where(x => allowed.Contains(x.Thick));
        return profiles.Select(x => x.Material);
    }

    public static EdgeAvailabilityEnum[] AllowedStatuses(EdgeAvailabilityEnum[]? availability) =>
        availability is { Length: > 0 } ? availability : [EdgeAvailabilityEnum.InStock, EdgeAvailabilityEnum.ToOrder];

    public static IQueryable<MaterialEdgeProfile> WithEdgeAvailability(CatalogDbContext dbContext, IQueryable<Material> materials)
    {
        var thin = CuttingEdgeSelection.MatchingThicknesses(0.4m);
        var medium = CuttingEdgeSelection.MatchingThicknesses(1m);
        var thick = CuttingEdgeSelection.MatchingThicknesses(2m);

        // Сначала проверяем единственность связи независимо от наличия. Например,
        // две связи на 0,8 и 1 мм не дают однозначно выбрать кромку для распила.
        var edges = dbContext.MaterialEdgeLinks.AsNoTracking()
            .Select(link => new { link.OwnerMaterialId, link.Edge.Size.Thickness, link.Edge.IsStockItem })
            .GroupBy(link => link.OwnerMaterialId)
            .Select(group => new
            {
                MaterialId = group.Key,
                Thin = group.Count(edge => thin.Contains(edge.Thickness)) != 1
                    ? EdgeAvailabilityEnum.Unavailable
                    : group.Count(edge => thin.Contains(edge.Thickness) && edge.IsStockItem) > 0
                        ? EdgeAvailabilityEnum.InStock : EdgeAvailabilityEnum.ToOrder,
                Medium = group.Count(edge => medium.Contains(edge.Thickness)) != 1
                    ? EdgeAvailabilityEnum.Unavailable
                    : group.Count(edge => medium.Contains(edge.Thickness) && edge.IsStockItem) > 0
                        ? EdgeAvailabilityEnum.InStock : EdgeAvailabilityEnum.ToOrder,
                Thick = group.Count(edge => thick.Contains(edge.Thickness)) != 1
                    ? EdgeAvailabilityEnum.Unavailable
                    : group.Count(edge => thick.Contains(edge.Thickness) && edge.IsStockItem) > 0
                        ? EdgeAvailabilityEnum.InStock : EdgeAvailabilityEnum.ToOrder
            });

        return materials.LeftJoin(edges, material => material.Id, edge => edge.MaterialId, (material, edge) =>
            new MaterialEdgeProfile
            {
                Material = material,
                Thin = (EdgeAvailabilityEnum?)edge!.Thin ?? EdgeAvailabilityEnum.Unavailable,
                Medium = (EdgeAvailabilityEnum?)edge.Medium ?? EdgeAvailabilityEnum.Unavailable,
                Thick = (EdgeAvailabilityEnum?)edge.Thick ?? EdgeAvailabilityEnum.Unavailable
            });
    }
}

internal sealed record MaterialEdgeProfile
{
    public required Material Material { get; init; }
    public required EdgeAvailabilityEnum Thin { get; init; }
    public required EdgeAvailabilityEnum Medium { get; init; }
    public required EdgeAvailabilityEnum Thick { get; init; }
}