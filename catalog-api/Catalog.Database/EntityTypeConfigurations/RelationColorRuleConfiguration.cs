using Catalog.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Database.EntityTypeConfigurations;

public sealed class RelationColorRuleConfiguration : IEntityTypeConfiguration<RelationColorRule>
{
    public void Configure(EntityTypeBuilder<RelationColorRule> eb)
    {
        eb.HasKey(x => x.Id);
        eb.Property(x => x.Color).IsRequired().HasMaxLength(7);
        eb.Property(x => x.MarkingKey).IsRequired();
        eb.HasIndex(x => x.MarkingKey).IsUnique();
        eb.Property(x => x.OrderByCol).HasDefaultValue(0);
        eb.HasIndex(x => new { x.OrderByCol, x.Id });

        eb.HasMany(x => x.Markings).WithMany().UsingEntity<RelationColorRuleMarking>(
            marking => marking.HasOne<RelationMarking>().WithMany().HasForeignKey(x => x.MarkingId).OnDelete(DeleteBehavior.Restrict),
            rule => rule.HasOne<RelationColorRule>().WithMany().HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Cascade),
            link =>
            {
                link.HasKey(x => x.Id);
                link.HasIndex(x => new { x.RuleId, x.MarkingId }).IsUnique();
            });
    }
}