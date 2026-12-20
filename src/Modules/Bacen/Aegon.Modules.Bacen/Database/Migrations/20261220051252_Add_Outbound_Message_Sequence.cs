using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Aegon.Modules.Bacen.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Outbound_Message_Sequence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_outbound_messages_ispb_status_enqueued_at_utc",
                schema: "bacen",
                table: "outbound_messages");

            migrationBuilder.AddColumn<long>(
                name: "sequence",
                schema: "bacen",
                table: "outbound_messages",
                type: "bigint",
                nullable: false)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn);

            migrationBuilder.CreateIndex(
                name: "ix_outbound_messages_ispb_status_sequence",
                schema: "bacen",
                table: "outbound_messages",
                columns: new[] { "ispb", "status", "sequence" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_outbound_messages_ispb_status_sequence",
                schema: "bacen",
                table: "outbound_messages");

            migrationBuilder.DropColumn(
                name: "sequence",
                schema: "bacen",
                table: "outbound_messages");

            migrationBuilder.CreateIndex(
                name: "ix_outbound_messages_ispb_status_enqueued_at_utc",
                schema: "bacen",
                table: "outbound_messages",
                columns: new[] { "ispb", "status", "enqueued_at_utc" });
        }
    }
}
