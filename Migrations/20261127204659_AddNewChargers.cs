using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddNewChargers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 1,
                column: "Speed",
                value: 24);

            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 2,
                column: "Speed",
                value: 24);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 1,
                column: "Speed",
                value: 22);

            migrationBuilder.UpdateData(
                table: "Chargers",
                keyColumn: "Id",
                keyValue: 2,
                column: "Speed",
                value: 22);
        }
    }
}
