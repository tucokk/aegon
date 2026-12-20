using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aegon.Modules.Bacen.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Outbound_Stream : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "outbound_messages",
                schema: "bacen",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    resource_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ispb = table.Column<string>(type: "character(8)", fixedLength: true, maxLength: 8, nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    stream_id = table.Column<Guid>(type: "uuid", nullable: true),
                    pull_token = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    enqueued_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    delivered_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    read_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbound_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "outbound_streams",
                schema: "bacen",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ispb = table.Column<string>(type: "character(8)", fixedLength: true, maxLength: 8, nullable: false),
                    current_token = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    previous_token = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_activity_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbound_streams", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_outbound_messages_ispb_status_enqueued_at_utc",
                schema: "bacen",
                table: "outbound_messages",
                columns: new[] { "ispb", "status", "enqueued_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_outbound_messages_resource_id",
                schema: "bacen",
                table: "outbound_messages",
                column: "resource_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_outbound_messages_stream_id_pull_token",
                schema: "bacen",
                table: "outbound_messages",
                columns: new[] { "stream_id", "pull_token" });

            migrationBuilder.CreateIndex(
                name: "ix_outbound_streams_current_token",
                schema: "bacen",
                table: "outbound_streams",
                column: "current_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_outbound_streams_ispb_status_last_activity_at_utc",
                schema: "bacen",
                table: "outbound_streams",
                columns: new[] { "ispb", "status", "last_activity_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_outbound_streams_previous_token",
                schema: "bacen",
                table: "outbound_streams",
                column: "previous_token");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "outbound_messages",
                schema: "bacen");

            migrationBuilder.DropTable(
                name: "outbound_streams",
                schema: "bacen");
        }
    }
}
