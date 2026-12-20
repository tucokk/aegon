using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aegon.Modules.Bacen.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Inbound_Messages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "inbound_messages",
                schema: "bacen",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    resource_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ispb = table.Column<string>(type: "character(8)", fixedLength: true, maxLength: 8, nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    received_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbound_messages", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_inbound_messages_resource_id",
                schema: "bacen",
                table: "inbound_messages",
                column: "resource_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inbound_messages",
                schema: "bacen");
        }
    }
}
