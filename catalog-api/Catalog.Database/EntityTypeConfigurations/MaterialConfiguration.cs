using Catalog.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Database.EntityTypeConfigurations;

public class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> eb)
    {
        eb.HasKey(x => x.Id);
        eb.Property(x => x.Article).IsRequired().HasMaxLength(100);
        eb.Property<string>("NormalizedArticle").IsRequired()
            .HasComputedColumnSql("lower(btrim(article))", stored: true);
        eb.HasIndex("NormalizedArticle").IsUnique();
        eb.Property(x => x.Name).IsRequired().HasMaxLength(250);
        eb.Property(x => x.SearchText).IsRequired().HasDefaultValue(string.Empty);
        eb.HasIndex(x => x.SearchText).HasMethod("gin").HasOperators("gin_trgm_ops");
        eb.Property(x => x.ExternalLink).HasMaxLength(250);
        eb.Property(x => x.StroydvorEnabled).HasDefaultValue(false);
        eb.Property(x => x.StroydvorArticle).HasMaxLength(100);
        eb.Property(x => x.StroydvorPrice).HasPrecision(18, 2).HasDefaultValue(0m);
        eb.Property(x => x.StroydvorInStock).HasDefaultValue(false);
        eb.Property(x => x.HideInLk).HasDefaultValue(false);
        eb.HasIndex(x => x.StroydvorProductId);
        eb.HasIndex(x => x.PricesChangedAt);
        eb.Property(x => x.OrderByCol).IsRequired().HasDefaultValue(0);
        eb.HasOne(a => a.Category)
            .WithMany(m => m.Materials)
            .HasForeignKey(b => b.CategoryId);
        eb.HasOne(x => x.MaterialSheetSize)
            .WithMany(x => x.Materials)
            .HasForeignKey(x => x.MaterialSheetSizeId)
            .OnDelete(DeleteBehavior.Restrict);
        eb.HasOne(x => x.MaterialManufacturer)
            .WithMany(x => x.Materials)
            .HasForeignKey(x => x.MaterialManufacturerId)
            .OnDelete(DeleteBehavior.Restrict);
        eb.HasOne(x => x.MaterialType)
            .WithMany(x => x.Materials)
            .HasForeignKey(x => x.MaterialTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        eb.HasOne(x => x.MaterialThickness)
            .WithMany(x => x.Materials)
            .HasForeignKey(x => x.MaterialThicknessId)
            .OnDelete(DeleteBehavior.Restrict);
        eb.HasMany(x => x.Images)
            .WithOne(x => x.Material)
            .HasForeignKey(x => x.MaterialId);
        eb.HasIndex(x => x.OrderByCol).IsUnique();
    }
}