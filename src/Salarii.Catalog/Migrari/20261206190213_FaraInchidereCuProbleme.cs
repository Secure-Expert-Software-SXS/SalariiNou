using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Catalog.Migrari
{
    /// <inheritdoc />
    public partial class FaraInchidereCuProbleme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "inchidere_luna_cu_probleme",
                table: "spitale");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "inchidere_luna_cu_probleme",
                table: "spitale",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
