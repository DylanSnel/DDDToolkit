using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Examples.Webshop.Ordering.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class EnumNamesAndChildTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // AddDDDToolkitConventions() names the table of the lines after the aggregate and the navigation. The rows stay.
            migrationBuilder.RenameTable(name: "OrderLine", schema: "ordering", newName: "OrderLines", newSchema: "ordering");
            migrationBuilder.Sql("EXEC sp_rename N'ordering.PK_OrderLine', N'PK_OrderLines', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'ordering.FK_OrderLine_Orders_OrderId', N'FK_OrderLines_Orders_OrderId', N'OBJECT';");

            // The status becomes the name of its value, such as 'Placed'. The column first holds the number as text.
            migrationBuilder.AlterColumn<string>(name: "Status", schema: "ordering", table: "Orders", type: "nvarchar(9)", maxLength: 9, nullable: false, oldClrType: typeof(int), oldType: "int");
            migrationBuilder.Sql("UPDATE [ordering].[Orders] SET [Status] = CASE [Status] WHEN N'0' THEN N'Placed' WHEN N'1' THEN N'Confirmed' WHEN N'2' THEN N'Cancelled' END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [ordering].[Orders] SET [Status] = CASE [Status] WHEN N'Placed' THEN N'0' WHEN N'Confirmed' THEN N'1' WHEN N'Cancelled' THEN N'2' END;");
            migrationBuilder.AlterColumn<int>(name: "Status", schema: "ordering", table: "Orders", type: "int", nullable: false, oldClrType: typeof(string), oldType: "nvarchar(9)", oldMaxLength: 9);

            migrationBuilder.Sql("EXEC sp_rename N'ordering.FK_OrderLines_Orders_OrderId', N'FK_OrderLine_Orders_OrderId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'ordering.PK_OrderLines', N'PK_OrderLine', N'OBJECT';");
            migrationBuilder.RenameTable(name: "OrderLines", schema: "ordering", newName: "OrderLine", newSchema: "ordering");
        }
    }
}
