using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalog.Database.Migrations;

/// <inheritdoc />
public partial class _20261223124546_AddUniqueMaterialArticle : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "normalized_article",
            schema: "catalog",
            table: "materials",
            type: "text",
            nullable: false,
            computedColumnSql: "lower(btrim(article))",
            stored: true);

        migrationBuilder.CreateIndex(
            name: "ix_materials_normalized_article",
            schema: "catalog",
            table: "materials",
            column: "normalized_article",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_materials_normalized_article",
            schema: "catalog",
            table: "materials");

        migrationBuilder.DropColumn(
            name: "normalized_article",
            schema: "catalog",
            table: "materials");
    }
}