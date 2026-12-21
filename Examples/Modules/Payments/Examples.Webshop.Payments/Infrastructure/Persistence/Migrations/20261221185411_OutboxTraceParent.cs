using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Examples.Webshop.Payments.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class OutboxTraceParent : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "TraceParent",
            schema: "payments",
            table: "OutboxMessages",
            type: "character varying(128)",
            maxLength: 128,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TraceParent",
            schema: "payments",
            table: "OutboxMessages");
    }
}
