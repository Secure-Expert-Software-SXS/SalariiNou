using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class InchidereLuna : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "intra_in_vechime",
                table: "tipuri_concediu",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            // Bazele existente: concediul fără plată și contractul suspendat nu intră în vechime (ca în programul
            // vechi); creșterea copilului intră. Un import nou (import --reface) ia bifa direct din programul vechi.
            migrationBuilder.Sql("""
                update tipuri_concediu set intra_in_vechime = false
                where categorie = 3 and denumire not ilike '%copil%';
                """);

            migrationBuilder.AddColumn<decimal>(
                name: "vechime_ore",
                table: "contracte",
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
                name: "intra_in_vechime",
                table: "tipuri_concediu");

            migrationBuilder.DropColumn(
                name: "vechime_ore",
                table: "contracte");
        }
    }
}
