using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddChargerCoordinates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "Chargers",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "Chargers",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Latitude", "Longitude" },
                values: new object[] { 51.503399999999999, -0.12759999999999999 });

            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Latitude", "Longitude" },
                values: new object[] { 51.5152, -0.1419 });

            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Latitude", "Longitude" },
                values: new object[] { 51.530799999999999, -0.12379999999999999 });

            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Latitude", "Longitude" },
                values: new object[] { 51.504899999999999, -0.0195 });

            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Latitude", "Longitude" },
                values: new object[] { 51.542999999999999, -0.0089999999999999993 });

            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Latitude", "Longitude" },
                values: new object[] { 51.539200000000001, -0.1426 });

            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Latitude", "Longitude" },
                values: new object[] { 51.461300000000001, -0.11559999999999999 });

            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Latitude", "Longitude" },
                values: new object[] { 51.472299999999997, -0.48849999999999999 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Chargers");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Chargers");
        }
    }
}
