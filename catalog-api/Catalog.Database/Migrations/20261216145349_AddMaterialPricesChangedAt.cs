using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalog.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddMaterialPricesChangedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "prices_changed_at",
                schema: "catalog",
                table: "materials",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_materials_prices_changed_at",
                schema: "catalog",
                table: "materials",
                column: "prices_changed_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_materials_prices_changed_at",
                schema: "catalog",
                table: "materials");

            migrationBuilder.DropColumn(
                name: "prices_changed_at",
                schema: "catalog",
                table: "materials");
        }
    }
}