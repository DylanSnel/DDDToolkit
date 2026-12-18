using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Examples.Webshop.Inventory.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class EnumNamesAndChildTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // AddDDDToolkitConventions() names the table of the lines after the aggregate and the navigation. The rows stay.
            migrationBuilder.RenameTable(name: "ReservedLine", schema: "inventory", newName: "StockReservationLines", newSchema: "inventory");
            migrationBuilder.Sql("EXEC sp_rename N'inventory.PK_ReservedLine', N'PK_StockReservationLines', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'inventory.FK_ReservedLine_StockReservations_StockReservationId', N'FK_StockReservationLines_StockReservations_StockReservationId', N'OBJECT';");

            // The status becomes the name of its value, such as 'Reserved'. The column first holds the number as text.
            migrationBuilder.AlterColumn<string>(name: "Status", schema: "inventory", table: "StockReservations", type: "nvarchar(8)", maxLength: 8, nullable: false, oldClrType: typeof(int), oldType: "int");
            migrationBuilder.Sql("UPDATE [inventory].[StockReservations] SET [Status] = CASE [Status] WHEN N'0' THEN N'Reserved' WHEN N'1' THEN N'Refused' WHEN N'2' THEN N'Released' END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [inventory].[StockReservations] SET [Status] = CASE [Status] WHEN N'Reserved' THEN N'0' WHEN N'Refused' THEN N'1' WHEN N'Released' THEN N'2' END;");
            migrationBuilder.AlterColumn<int>(name: "Status", schema: "inventory", table: "StockReservations", type: "int", nullable: false, oldClrType: typeof(string), oldType: "nvarchar(8)", oldMaxLength: 8);

            migrationBuilder.Sql("EXEC sp_rename N'inventory.FK_StockReservationLines_StockReservations_StockReservationId', N'FK_ReservedLine_StockReservations_StockReservationId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'inventory.PK_StockReservationLines', N'PK_ReservedLine', N'OBJECT';");
            migrationBuilder.RenameTable(name: "StockReservationLines", schema: "inventory", newName: "ReservedLine", newSchema: "inventory");
        }
    }
}
