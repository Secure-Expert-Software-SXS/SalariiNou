using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class ZileAbsente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ore_absente",
                table: "ore_speciale",
                newName: "zile_absente");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "zile_absente",
                table: "ore_speciale",
                newName: "ore_absente");
        }
    }
}
