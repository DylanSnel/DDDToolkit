using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Examples.Webshop.Ordering.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class CatalogPriceChanges : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CatalogPriceChanges",
            schema: "ordering",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Sku = table.Column<string>(type: "text", nullable: false),
                PricedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Price_Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Price_Currency = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CatalogPriceChanges", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CatalogPriceChanges_Sku",
            schema: "ordering",
            table: "CatalogPriceChanges",
            column: "Sku");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CatalogPriceChanges",
            schema: "ordering");
    }
}
