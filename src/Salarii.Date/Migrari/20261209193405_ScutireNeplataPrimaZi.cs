using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class ScutireNeplataPrimaZi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "scutit_neplata_prima_zi",
                table: "tipuri_concediu_medical",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Bazele existente: codurile exceptate de lege (07, 08, 15), ca în șablonul național.
            migrationBuilder.Sql(
                "UPDATE tipuri_concediu_medical SET scutit_neplata_prima_zi = TRUE " +
                "WHERE trim(cod_indemnizatie) IN ('07', '08', '15');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "scutit_neplata_prima_zi",
                table: "tipuri_concediu_medical");
        }
    }
}
