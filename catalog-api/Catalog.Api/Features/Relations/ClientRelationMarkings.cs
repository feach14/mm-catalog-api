using Catalog.Api.Features.Edges.Helpers;

namespace Catalog.Api.Features.Relations;

internal static class ClientRelationMarkings
{
    private static readonly string InternalName = WithoutWhitespace(CuttingEdgeSelection.VekMarkingName);

    public static bool IsVisible(string name) =>
        !string.Equals(WithoutWhitespace(name), InternalName, StringComparison.OrdinalIgnoreCase);

    private static string WithoutWhitespace(string name) => string.Concat(name.Where(c => !char.IsWhiteSpace(c)));
}