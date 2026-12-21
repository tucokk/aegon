using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aegon.Modules.Bacen.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Pi_Accounts_And_Payments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "definition",
                schema: "bacen",
                table: "inbound_messages",
                type: "character varying(35)",
                maxLength: 35,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "payments",
                schema: "bacen",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    end_to_end_identifier = table.Column<string>(type: "character(32)", fixedLength: true, maxLength: 32, nullable: false),
                    payer_ispb = table.Column<string>(type: "character(8)", fixedLength: true, maxLength: 8, nullable: false),
                    receiver_ispb = table.Column<string>(type: "character(8)", fixedLength: true, maxLength: 8, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    service_level = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    rejection_reason = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    rejection_details = table.Column<string>(type: "character varying(105)", maxLength: 105, nullable: true),
                    received_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    settled_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    rejected_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    original_instruction = table.Column<string>(type: "text", nullable: false),
                    original_instruction_hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payments", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "pi_accounts",
                schema: "bacen",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ispb = table.Column<string>(type: "character(8)", fixedLength: true, maxLength: 8, nullable: false),
                    balance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    blocked_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    opened_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pi_accounts", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_payments_end_to_end_identifier",
                schema: "bacen",
                table: "payments",
                column: "end_to_end_identifier",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pi_accounts_ispb",
                schema: "bacen",
                table: "pi_accounts",
                column: "ispb",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payments",
                schema: "bacen");

            migrationBuilder.DropTable(
                name: "pi_accounts",
                schema: "bacen");

            migrationBuilder.DropColumn(
                name: "definition",
                schema: "bacen",
                table: "inbound_messages");
        }
    }
}
