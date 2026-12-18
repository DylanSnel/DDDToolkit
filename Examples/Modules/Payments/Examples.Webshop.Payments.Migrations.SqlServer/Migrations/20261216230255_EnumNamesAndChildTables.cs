using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Examples.Webshop.Payments.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class EnumNamesAndChildTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The status becomes the name of its value, such as 'Pending'. The column first holds the number as text.
            migrationBuilder.AlterColumn<string>(name: "Status", schema: "payments", table: "Payments", type: "nvarchar(8)", maxLength: 8, nullable: false, oldClrType: typeof(int), oldType: "int");
            migrationBuilder.Sql("UPDATE [payments].[Payments] SET [Status] = CASE [Status] WHEN N'0' THEN N'Pending' WHEN N'1' THEN N'Captured' WHEN N'2' THEN N'Declined' WHEN N'3' THEN N'Voided' END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [payments].[Payments] SET [Status] = CASE [Status] WHEN N'Pending' THEN N'0' WHEN N'Captured' THEN N'1' WHEN N'Declined' THEN N'2' WHEN N'Voided' THEN N'3' END;");
            migrationBuilder.AlterColumn<int>(name: "Status", schema: "payments", table: "Payments", type: "int", nullable: false, oldClrType: typeof(string), oldType: "nvarchar(8)", oldMaxLength: 8);
        }
    }
}
