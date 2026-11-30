using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class NewChargerData : Migration
    {
        /// <inheritdoc />
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Najpierw usuwamy rezerwacje powiązane z mockowanymi ładowarkami, a potem same ładowarki.
            migrationBuilder.Sql("""
                DELETE FROM "Reservations"
                WHERE "ChargerId" IN (
                    SELECT "Id"
                    FROM "Chargers"
                    WHERE "Id" BETWEEN 1 AND 8
                );

                DELETE FROM "Chargers"
                WHERE "Id" BETWEEN 1 AND 8;

                SELECT setval(
                    pg_get_serial_sequence('"Chargers"', 'Id'),
                    COALESCE((SELECT MAX("Id") FROM "Chargers"), 0) + 1,
                    false
                );
                """);

            migrationBuilder.AlterColumn<double>(
                name: "Speed",
                table: "Chargers",
                type: "double precision",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<int>(
                name: "OpenChargeMapId",
                table: "Chargers",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Chargers_OpenChargeMapId",
                table: "Chargers",
                column: "OpenChargeMapId",
                unique: true,
                filter: "\"OpenChargeMapId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Chargers_OpenChargeMapId",
                table: "Chargers");

            migrationBuilder.DropColumn(
                name: "OpenChargeMapId",
                table: "Chargers");

            migrationBuilder.AlterColumn<int>(
                name: "Speed",
                table: "Chargers",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(double),
                oldType: "double precision",
                oldNullable: true);

            migrationBuilder.InsertData(
                table: "Chargers",
                columns: new[] { "Id", "Latitude", "Location", "Longitude", "Name", "Speed" },
                values: new object[,]
                {
                    { 1, 51.503399999999999, "London, 10 Downing Street, Westminster", -0.12759999999999999, "Charger A1", 24 },
                    { 2, 51.5152, "London, Oxford Street 200, West End", -0.1419, "Charger B2", 24 },
                    { 3, 51.530799999999999, "London, King's Cross Station, Euston Road", -0.12379999999999999, "Charger C3", 19 },
                    { 4, 51.504899999999999, "London, Canary Wharf, 1 Canada Square", -0.0195, "Charger D4", 18 },
                    { 5, 51.542999999999999, "London, Westfield Stratford City, Montfichet Road", -0.0089999999999999993, "Charger E5", 24 },
                    { 6, 51.539200000000001, "London, Camden High Street 50, Camden Town", -0.1426, "Charger F6", 22 },
                    { 7, 51.461300000000001, "London, Brixton Road 100, Brixton", -0.11559999999999999, "Charger G7", 19 },
                    { 8, 51.472299999999997, "London, Heathrow Airport, Terminal 5", -0.48849999999999999, "Charger H8", 20 }
                });
        }
    }
}
