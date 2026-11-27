using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Chargers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Speed = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chargers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Reservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChargerId = table.Column<int>(type: "integer", nullable: false),
                    StartUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CancelledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reservations_Chargers_ChargerId",
                        column: x => x.ChargerId,
                        principalTable: "Chargers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Chargers",
                columns: new[] { "Id", "Location", "Name", "Speed" },
                values: new object[,]
                {
                    { 1, "London, 10 Downing Street, Westminster", "Charger A1", 22 },
                    { 2, "London, Oxford Street 200, West End", "Charger B2", 22 },
                    { 3, "London, King's Cross Station, Euston Road", "Charger C3", 19 },
                    { 4, "London, Canary Wharf, 1 Canada Square", "Charger D4", 18 },
                    { 5, "London, Westfield Stratford City, Montfichet Road", "Charger E5", 24 },
                    { 6, "London, Camden High Street 50, Camden Town", "Charger F6", 22 },
                    { 7, "London, Brixton Road 100, Brixton", "Charger G7", 19 },
                    { 8, "London, Heathrow Airport, Terminal 5", "Charger H8", 20 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_ChargerId_StartUtc",
                table: "Reservations",
                columns: new[] { "ChargerId", "StartUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_ClientId_StartUtc",
                table: "Reservations",
                columns: new[] { "ClientId", "StartUtc" });

            migrationBuilder.Sql(@"CREATE EXTENSION IF NOT EXISTS btree_gist;");
            migrationBuilder.Sql(@"
                ALTER TABLE ""Reservations""
                ADD CONSTRAINT ""no_overlapping_reservations""
                EXCLUDE USING gist (
                    ""ChargerId"" WITH =,
                    tstzrange(""StartUtc"", ""EndUtc"") WITH &&
                ) WHERE (""CancelledAtUtc"" IS NULL);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE ""Reservations"" DROP CONSTRAINT IF EXISTS ""no_overlapping_reservations"";");
            migrationBuilder.DropTable(
                name: "Reservations");

            migrationBuilder.DropTable(
                name: "Chargers");
        }
    }
}
