using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EvCharging.Infrastructure.Persistence.Migrations
{
    public partial class InitialCreate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "chargers",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    power_kw = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: false),
                    connector_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_chargers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "reservations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    charger_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    start_time = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    end_time = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reservations", x => x.id);
                    table.CheckConstraint("ck_reservations_end_after_start", "end_time > start_time");
                    table.CheckConstraint("ck_reservations_status", "status IN ('Active', 'Cancelled')");
                    table.ForeignKey(
                        name: "fk_reservations_chargers_charger_id",
                        column: x => x.charger_id,
                        principalTable: "chargers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "chargers",
                columns: new[] { "id", "code", "connector_type", "location", "name", "power_kw" },
                values: new object[,]
                {
                    { 1, "LDN-01", "CCS2", "Goods Way, London N1C 4UR", "London King's Cross", 150m },
                    { 2, "LDN-02", "CCS2", "Canada Square, London E14 5AB", "London Canary Wharf", 50m },
                    { 3, "MAN-01", "Type 2", "Ducie Street, Manchester M1 2JW", "Manchester Piccadilly", 22m },
                    { 4, "EDI-01", "CCS2", "Market Street, Edinburgh EH1 1BB", "Edinburgh Waverley", 100m },
                    { 5, "BRS-01", "Type 2", "Station Approach, Bristol BS1 6QF", "Bristol Temple Meads", 7.4m }
                });

            migrationBuilder.CreateIndex(
                name: "ix_chargers_code",
                table: "chargers",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reservations_charger_id_start_time",
                table: "reservations",
                columns: new[] { "charger_id", "start_time" });

            migrationBuilder.CreateIndex(
                name: "ix_reservations_user_id",
                table: "reservations",
                column: "user_id");

            migrationBuilder.Sql("""
                ALTER TABLE reservations
                ADD CONSTRAINT ex_reservations_no_overlap
                EXCLUDE USING gist (
                    charger_id WITH =,
                    tstzrange(start_time, end_time, '[)') WITH &&
                )
                WHERE (status = 'Active');
                """);

            migrationBuilder.Sql("ALTER TABLE chargers ALTER COLUMN id RESTART WITH 100;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reservations");

            migrationBuilder.DropTable(
                name: "chargers");
        }
    }
}
