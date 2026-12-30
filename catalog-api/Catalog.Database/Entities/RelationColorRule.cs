namespace Catalog.Database.Entities;

public sealed class RelationColorRule
{
    public int Id { get; private set; }
    public required string Color { get; set; }
    public int OrderByCol { get; set; }
    public string MarkingKey { get; private set; } = null!;
    public List<RelationMarking> Markings { get; private set; } = [];

    public void SetMarkings(List<RelationMarking> markings)
    {
        Markings = markings;
        MarkingKey = GetMarkingKey(markings.Select(marking => marking.Id));
    }

    public static string GetMarkingKey(IEnumerable<int> markingIds) => string.Join(',', markingIds.Order());
}