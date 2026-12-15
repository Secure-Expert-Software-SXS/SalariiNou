using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class InghetareLunaInchisa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "fond_handicap_la_inchidere",
                table: "luni",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "randuri_nota_la_inchidere",
                table: "luni",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "fond_handicap_la_inchidere",
                table: "luni");

            migrationBuilder.DropColumn(
                name: "randuri_nota_la_inchidere",
                table: "luni");
        }
    }
}
