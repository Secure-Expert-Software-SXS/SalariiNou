using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class SalariiFunctiiPeGradatii : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "salariu_gradatie0",
                table: "functii",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "salariu_gradatie1",
                table: "functii",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "salariu_gradatie2",
                table: "functii",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "salariu_gradatie3",
                table: "functii",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "salariu_gradatie4",
                table: "functii",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "salariu_gradatie5",
                table: "functii",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "salariu_gradatie0",
                table: "functii");

            migrationBuilder.DropColumn(
                name: "salariu_gradatie1",
                table: "functii");

            migrationBuilder.DropColumn(
                name: "salariu_gradatie2",
                table: "functii");

            migrationBuilder.DropColumn(
                name: "salariu_gradatie3",
                table: "functii");

            migrationBuilder.DropColumn(
                name: "salariu_gradatie4",
                table: "functii");

            migrationBuilder.DropColumn(
                name: "salariu_gradatie5",
                table: "functii");
        }
    }
}
