using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class PensieLimitaVarsta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "elev_student",
                table: "persoane",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "pensie_limita_varsta",
                table: "persoane",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Până acum „Pensionar” scutea de baza minimă, ca în programul vechi: cei de azi rămân scutiți (limită de vârstă),
            // iar cine are alt fel de pensie se schimbă din fișă.
            migrationBuilder.Sql("UPDATE persoane SET pensie_limita_varsta = pensionar;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "elev_student",
                table: "persoane");

            migrationBuilder.DropColumn(
                name: "pensie_limita_varsta",
                table: "persoane");
        }
    }
}
