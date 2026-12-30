namespace Catalog.Database.Entities;

public sealed class RelationColorRuleMarking
{
    public int Id { get; private set; }
    public int RuleId { get; init; }
    public int MarkingId { get; init; }
}