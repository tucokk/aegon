using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Aegon.Modules.Bacen.Database.Migrations
{
    /// <inheritdoc />
    public partial class Create_Database : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "bacen");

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
                    received_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    definition = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: true),
                    processed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbound_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "inbox_message_consumers",
                schema: "bacen",
                columns: table => new
                {
                    inbox_message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbox_message_consumers", x => new { x.inbox_message_id, x.name });
                });

            migrationBuilder.CreateTable(
                name: "inbox_messages",
                schema: "bacen",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    content = table.Column<string>(type: "jsonb", maxLength: 2000, nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    processed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    next_attempt_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "outbound_messages",
                schema: "bacen",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    resource_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ispb = table.Column<string>(type: "character(8)", fixedLength: true, maxLength: 8, nullable: false),
                    definition = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: true),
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

            migrationBuilder.CreateTable(
                name: "outbox_message_consumers",
                schema: "bacen",
                columns: table => new
                {
                    outbox_message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_message_consumers", x => new { x.outbox_message_id, x.name });
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "bacen",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    content = table.Column<string>(type: "jsonb", maxLength: 2000, nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    processed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    next_attempt_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_messages", x => x.id);
                });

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
                name: "ix_inbound_messages_resource_id",
                schema: "bacen",
                table: "inbound_messages",
                column: "resource_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_inbox_messages_status_occurred_at_utc",
                schema: "bacen",
                table: "inbox_messages",
                columns: new[] { "status", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_outbound_messages_ispb_status_sequence",
                schema: "bacen",
                table: "outbound_messages",
                columns: new[] { "ispb", "status", "sequence" });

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

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_status_occurred_at_utc",
                schema: "bacen",
                table: "outbox_messages",
                columns: new[] { "status", "occurred_at_utc" });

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
                name: "inbound_messages",
                schema: "bacen");

            migrationBuilder.DropTable(
                name: "inbox_message_consumers",
                schema: "bacen");

            migrationBuilder.DropTable(
                name: "inbox_messages",
                schema: "bacen");

            migrationBuilder.DropTable(
                name: "outbound_messages",
                schema: "bacen");

            migrationBuilder.DropTable(
                name: "outbound_streams",
                schema: "bacen");

            migrationBuilder.DropTable(
                name: "outbox_message_consumers",
                schema: "bacen");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "bacen");

            migrationBuilder.DropTable(
                name: "payments",
                schema: "bacen");

            migrationBuilder.DropTable(
                name: "pi_accounts",
                schema: "bacen");
        }
    }
}
