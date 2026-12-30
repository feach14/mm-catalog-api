using Catalog.Api.Features.Edges.Dto;

namespace Catalog.Api.Features.Edges.Helpers;

internal sealed record LinkedEdge(decimal Thickness, bool IsStockItem);

internal static class CuttingEdgeSelection
{
    public const string VekMarkingName = "Век ЛК";

    public static decimal[] Thicknesses => [0.4m, 1m, 2m];

    public static decimal[] MatchingThicknesses(decimal cuttingThickness) =>
        cuttingThickness == 1m ? [1m, 0.8m] : [cuttingThickness];

    public static CuttingEdgeOptionDto[] GetOptions(LinkedEdge[] linkedEdges)
    {
        return Thicknesses.Select(Option).ToArray();

        CuttingEdgeOptionDto Option(decimal cuttingThickness)
        {
            var thicknesses = MatchingThicknesses(cuttingThickness);
            // Как и при расчёте цены, нужна ровно одна подходящая связь.
            var matches = linkedEdges.Where(edge => thicknesses.Contains(edge.Thickness)).Take(2).ToArray();
            var selected = matches.Length == 1 ? matches[0] : null;
            return new CuttingEdgeOptionDto(cuttingThickness, selected?.Thickness, selected?.IsStockItem);
        }
    }
}