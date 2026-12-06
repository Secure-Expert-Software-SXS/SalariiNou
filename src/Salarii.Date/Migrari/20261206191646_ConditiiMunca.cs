using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class ConditiiMunca : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "conditii_munca",
                table: "contracte_incadrari",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Casa de sănătate a contractului devine codul din D112 (denumirile programului vechi, din case_asig.dbf).
            migrationBuilder.Sql("""
                UPDATE contracte SET casa_asigurari = CASE upper(trim(casa_asigurari))
                    WHEN 'CASMB' THEN '_B' WHEN 'OPSNAJ' THEN '_A' WHEN 'CASMTCT' THEN '_T' ELSE upper(trim(casa_asigurari)) END;
                """);

            // CAS-ul angajatorului pentru condiții deosebite (4%) și speciale (8%), Codul fiscal art. 138: parametri noi,
            // ca în șablonul național. Se adaugă doar la spitalele care au deja parametri (cele noi îi primesc din șablon).
            migrationBuilder.Sql("""
                INSERT INTO parametri_legali (cod, valabil_de_la, valabil_pana_la, valoare, adaugat_de_spital)
                SELECT v.cod, DATE '2018-01-01', NULL, v.valoare, false
                FROM (VALUES ('ProcentCasAngajatorDeosebite', 4), ('ProcentCasAngajatorSpeciale', 8)) AS v(cod, valoare)
                WHERE EXISTS (SELECT 1 FROM parametri_legali)
                  AND NOT EXISTS (SELECT 1 FROM parametri_legali p WHERE p.cod = v.cod);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "conditii_munca",
                table: "contracte_incadrari");
        }
    }
}
