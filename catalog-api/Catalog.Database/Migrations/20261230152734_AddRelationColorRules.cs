using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Catalog.Database.Migrations;

/// <inheritdoc />
public partial class _20261230152734_AddRelationColorRules : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "relation_color_rules",
            schema: "catalog",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                order_by_col = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                marking_key = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_relation_color_rules", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "relation_color_rule_markings",
            schema: "catalog",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                rule_id = table.Column<int>(type: "integer", nullable: false),
                marking_id = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_relation_color_rule_markings", x => x.id);
                table.ForeignKey(
                    name: "fk_relation_color_rule_markings_relation_color_rules_rule_id",
                    column: x => x.rule_id,
                    principalSchema: "catalog",
                    principalTable: "relation_color_rules",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_relation_color_rule_markings_relation_markings_marking_id",
                    column: x => x.marking_id,
                    principalSchema: "catalog",
                    principalTable: "relation_markings",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_relation_color_rule_markings_marking_id",
            schema: "catalog",
            table: "relation_color_rule_markings",
            column: "marking_id");

        migrationBuilder.CreateIndex(
            name: "ix_relation_color_rule_markings_rule_id_marking_id",
            schema: "catalog",
            table: "relation_color_rule_markings",
            columns: new[] { "rule_id", "marking_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_relation_color_rules_marking_key",
            schema: "catalog",
            table: "relation_color_rules",
            column: "marking_key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_relation_color_rules_order_by_col_id",
            schema: "catalog",
            table: "relation_color_rules",
            columns: new[] { "order_by_col", "id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "relation_color_rule_markings",
            schema: "catalog");

        migrationBuilder.DropTable(
            name: "relation_color_rules",
            schema: "catalog");
    }
}