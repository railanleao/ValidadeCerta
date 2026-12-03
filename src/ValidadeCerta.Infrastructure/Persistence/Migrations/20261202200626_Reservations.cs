using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ValidadeCerta.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Reservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_reservations_store_id_code",
                table: "reservations");

            migrationBuilder.DropColumn(
                name: "consumer_confirmed_pickup",
                table: "reservations");

            migrationBuilder.AddColumn<string>(
                name: "check_in_token",
                table: "stores",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "expired_at",
                table: "reservations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pickup_method",
                table: "reservations",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reminder_sent_at",
                table: "reservations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "check_in_scan_counts",
                columns: table => new
                {
                    store_id = table.Column<Guid>(type: "uuid", nullable: false),
                    hour = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_check_in_scan_counts", x => new { x.store_id, x.hour });
                    table.ForeignKey(
                        name: "fk_check_in_scan_counts_stores_store_id",
                        column: x => x.store_id,
                        principalTable: "stores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("UPDATE stores SET check_in_token = substr(replace(gen_random_uuid()::text, '-', ''), 1, 16) WHERE check_in_token = '';");
            migrationBuilder.Sql("UPDATE reservations SET status = 'Active' WHERE status = 'Pending';");
            migrationBuilder.Sql("UPDATE reservations SET status = 'PickedUp' WHERE status = 'Disputed';");

            migrationBuilder.CreateIndex(
                name: "ix_stores_check_in_token",
                table: "stores",
                column: "check_in_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reservations_store_id_code",
                table: "reservations",
                columns: new[] { "store_id", "code" },
                unique: true,
                filter: "status = 'Active'");

            migrationBuilder.CreateIndex(
                name: "ix_reservations_store_id_created_at",
                table: "reservations",
                columns: new[] { "store_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "check_in_scan_counts");

            migrationBuilder.DropIndex(
                name: "ix_stores_check_in_token",
                table: "stores");

            migrationBuilder.DropIndex(
                name: "ix_reservations_store_id_code",
                table: "reservations");

            migrationBuilder.DropIndex(
                name: "ix_reservations_store_id_created_at",
                table: "reservations");

            migrationBuilder.DropColumn(
                name: "check_in_token",
                table: "stores");

            migrationBuilder.DropColumn(
                name: "expired_at",
                table: "reservations");

            migrationBuilder.DropColumn(
                name: "pickup_method",
                table: "reservations");

            migrationBuilder.DropColumn(
                name: "reminder_sent_at",
                table: "reservations");

            migrationBuilder.AddColumn<bool>(
                name: "consumer_confirmed_pickup",
                table: "reservations",
                type: "boolean",
                nullable: true);

            migrationBuilder.Sql("UPDATE reservations SET status = 'Pending' WHERE status = 'Active';");

            migrationBuilder.CreateIndex(
                name: "ix_reservations_store_id_code",
                table: "reservations",
                columns: new[] { "store_id", "code" },
                unique: true,
                filter: "status = 'Pending'");
        }
    }
}
