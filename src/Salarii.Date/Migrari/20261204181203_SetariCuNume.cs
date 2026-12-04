using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class SetariCuNume : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Setările numerotate ale programului vechi se mută, ca referință, în setari_program_vechi; tabelul setari
            // primește setările cu nume. Bazele importate înainte de această versiune se reimportă (import --reface),
            // ca setările să fie traduse; până atunci calculul folosește valorile implicite.
            migrationBuilder.CreateTable(
                name: "setari_program_vechi",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    numar = table.Column<int>(type: "integer", nullable: false),
                    descriere = table.Column<string>(type: "text", nullable: false),
                    valoare_numerica = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    valoare_text = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_setari_program_vechi", x => x.id);
                });

            migrationBuilder.Sql("""
                INSERT INTO setari_program_vechi (numar, descriere, valoare_numerica, valoare_text)
                SELECT DISTINCT ON (numar) numar, descriere, valoare_numerica, valoare_text
                FROM setari ORDER BY numar, valabil_de_la DESC;
                DELETE FROM setari;
                """);

            migrationBuilder.DropIndex(name: "IX_setari_numar_valabil_de_la", table: "setari");
            migrationBuilder.DropColumn(name: "numar", table: "setari");
            migrationBuilder.DropColumn(name: "descriere", table: "setari");
            migrationBuilder.DropColumn(name: "valoare_numerica", table: "setari");
            migrationBuilder.DropColumn(name: "valoare_text", table: "setari");
            migrationBuilder.AddColumn<string>(name: "cod", table: "setari", type: "text", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "valoare", table: "setari", type: "text", nullable: false, defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_setari_cod_valabil_de_la",
                table: "setari",
                columns: new[] { "cod", "valabil_de_la" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_setari_program_vechi_numar",
                table: "setari_program_vechi",
                column: "numar",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Înapoi la setările numerotate: se refac din copia de referință (cele cu nume se pierd).
            migrationBuilder.DropIndex(name: "IX_setari_cod_valabil_de_la", table: "setari");
            migrationBuilder.Sql("DELETE FROM setari;");
            migrationBuilder.DropColumn(name: "cod", table: "setari");
            migrationBuilder.DropColumn(name: "valoare", table: "setari");
            migrationBuilder.AddColumn<int>(name: "numar", table: "setari", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<string>(name: "descriere", table: "setari", type: "text", nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<decimal>(name: "valoare_numerica", table: "setari", type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<string>(name: "valoare_text", table: "setari", type: "text", nullable: false, defaultValue: "");
            migrationBuilder.Sql("""
                INSERT INTO setari (numar, descriere, valabil_de_la, valoare_numerica, valoare_text)
                SELECT numar, descriere, DATE '2000-01-01', valoare_numerica, valoare_text FROM setari_program_vechi;
                """);
            migrationBuilder.CreateIndex(
                name: "IX_setari_numar_valabil_de_la",
                table: "setari",
                columns: new[] { "numar", "valabil_de_la" },
                unique: true);
            migrationBuilder.DropTable(name: "setari_program_vechi");
        }
    }
}
