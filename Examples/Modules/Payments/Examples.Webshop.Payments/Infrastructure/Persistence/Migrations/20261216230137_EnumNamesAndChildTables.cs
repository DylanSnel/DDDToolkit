using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Examples.Webshop.Payments.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnumNamesAndChildTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The status becomes the name of its value, such as 'Pending'. Each stored number maps to its name.
            migrationBuilder.Sql("""ALTER TABLE payments."Payments" ALTER COLUMN "Status" TYPE character varying(8) USING (CASE "Status" WHEN 0 THEN 'Pending' WHEN 1 THEN 'Captured' WHEN 2 THEN 'Declined' WHEN 3 THEN 'Voided' END);""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE payments."Payments" ALTER COLUMN "Status" TYPE integer USING (CASE "Status" WHEN 'Pending' THEN 0 WHEN 'Captured' THEN 1 WHEN 'Declined' THEN 2 WHEN 'Voided' THEN 3 END);""");
        }
    }
}
