using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aegon.Modules.Bacen.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Simulated_Failures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "accepted_at_utc",
                schema: "bacen",
                table: "payments",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // Payments received before t0' was recorded: the receipt by the SPI is the closest instant
            migrationBuilder.Sql("UPDATE bacen.payments SET accepted_at_utc = received_at_utc;");

            migrationBuilder.AddColumn<DateTime>(
                name: "returned_at_utc",
                schema: "bacen",
                table: "outbound_messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_payments_status_accepted_at_utc",
                schema: "bacen",
                table: "payments",
                columns: new[] { "status", "accepted_at_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_payments_status_accepted_at_utc",
                schema: "bacen",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "accepted_at_utc",
                schema: "bacen",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "returned_at_utc",
                schema: "bacen",
                table: "outbound_messages");
        }
    }
}
