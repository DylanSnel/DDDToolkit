using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Examples.Webshop.Inventory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnumNamesAndChildTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // AddDDDToolkitConventions() names the table of the lines after the aggregate and the navigation. The rows stay.
            migrationBuilder.RenameTable(name: "ReservedLine", schema: "inventory", newName: "StockReservationLines", newSchema: "inventory");
            migrationBuilder.Sql("""ALTER TABLE inventory."StockReservationLines" RENAME CONSTRAINT "PK_ReservedLine" TO "PK_StockReservationLines";""");
            migrationBuilder.Sql("""ALTER TABLE inventory."StockReservationLines" RENAME CONSTRAINT "FK_ReservedLine_StockReservations_StockReservationId" TO "FK_StockReservationLines_StockReservations_StockReservationId";""");

            // The status becomes the name of its value, such as 'Reserved'. Each stored number maps to its name.
            migrationBuilder.Sql("""ALTER TABLE inventory."StockReservations" ALTER COLUMN "Status" TYPE character varying(8) USING (CASE "Status" WHEN 0 THEN 'Reserved' WHEN 1 THEN 'Refused' WHEN 2 THEN 'Released' END);""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE inventory."StockReservations" ALTER COLUMN "Status" TYPE integer USING (CASE "Status" WHEN 'Reserved' THEN 0 WHEN 'Refused' THEN 1 WHEN 'Released' THEN 2 END);""");

            migrationBuilder.Sql("""ALTER TABLE inventory."StockReservationLines" RENAME CONSTRAINT "FK_StockReservationLines_StockReservations_StockReservationId" TO "FK_ReservedLine_StockReservations_StockReservationId";""");
            migrationBuilder.Sql("""ALTER TABLE inventory."StockReservationLines" RENAME CONSTRAINT "PK_StockReservationLines" TO "PK_ReservedLine";""");
            migrationBuilder.RenameTable(name: "StockReservationLines", schema: "inventory", newName: "ReservedLine", newSchema: "inventory");
        }
    }
}
