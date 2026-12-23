using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aegon.Modules.Accounts.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Trace_Context : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "trace_context",
                schema: "accounts",
                table: "outbox_messages",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "trace_context",
                schema: "accounts",
                table: "inbox_messages",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "trace_context",
                schema: "accounts",
                table: "outbox_messages");

            migrationBuilder.DropColumn(
                name: "trace_context",
                schema: "accounts",
                table: "inbox_messages");
        }
    }
}
