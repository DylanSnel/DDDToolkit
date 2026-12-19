using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Examples.Webshop.Ordering.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnumNamesAndChildTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // AddDDDToolkitConventions() names the table of the lines after the aggregate and the navigation. The rows stay.
            migrationBuilder.RenameTable(name: "OrderLine", schema: "ordering", newName: "OrderLines", newSchema: "ordering");
            migrationBuilder.Sql("""ALTER TABLE ordering."OrderLines" RENAME CONSTRAINT "PK_OrderLine" TO "PK_OrderLines";""");
            migrationBuilder.Sql("""ALTER TABLE ordering."OrderLines" RENAME CONSTRAINT "FK_OrderLine_Orders_OrderId" TO "FK_OrderLines_Orders_OrderId";""");

            // The status becomes the name of its value, such as 'Placed'. Each stored number maps to its name.
            migrationBuilder.Sql("""ALTER TABLE ordering."Orders" ALTER COLUMN "Status" TYPE character varying(9) USING (CASE "Status" WHEN 0 THEN 'Placed' WHEN 1 THEN 'Confirmed' WHEN 2 THEN 'Cancelled' END);""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE ordering."Orders" ALTER COLUMN "Status" TYPE integer USING (CASE "Status" WHEN 'Placed' THEN 0 WHEN 'Confirmed' THEN 1 WHEN 'Cancelled' THEN 2 END);""");

            migrationBuilder.Sql("""ALTER TABLE ordering."OrderLines" RENAME CONSTRAINT "FK_OrderLines_Orders_OrderId" TO "FK_OrderLine_Orders_OrderId";""");
            migrationBuilder.Sql("""ALTER TABLE ordering."OrderLines" RENAME CONSTRAINT "PK_OrderLines" TO "PK_OrderLine";""");
            migrationBuilder.RenameTable(name: "OrderLines", schema: "ordering", newName: "OrderLine", newSchema: "ordering");
        }
    }
}
