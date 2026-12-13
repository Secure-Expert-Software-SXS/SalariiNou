using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class FondHandicap : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Vărsământul pentru persoanele cu handicap neîncadrate (Legea 448/2006, art. 78): parametri noi, ca în șablonul
            // național. Se adaugă doar la spitalele care au deja parametri (cele noi îi primesc din șablon).
            migrationBuilder.Sql("""
                INSERT INTO parametri_legali (cod, valabil_de_la, valabil_pana_la, valoare, adaugat_de_spital)
                SELECT v.cod, DATE '2017-09-01', NULL, v.valoare, false
                FROM (VALUES ('FondHandicapProcentAngajati', 4), ('FondHandicapPragAngajati', 50),
                             ('FondHandicapProcentSalariuMinim', 100)) AS v(cod, valoare)
                WHERE EXISTS (SELECT 1 FROM parametri_legali)
                  AND NOT EXISTS (SELECT 1 FROM parametri_legali p WHERE p.cod = v.cod);
                """);

            // Invaliditatea de gradul III se numără printre angajații cu handicap (art. 77 alin. 2), fără scutiri.
            migrationBuilder.Sql("""
                INSERT INTO grade_handicap (id, denumire, inclus_fond_handicap, scutit_impozit, scutit_cas, scutit_cass)
                SELECT (SELECT max(id) + 1 FROM grade_handicap), 'Invaliditate gradul III', true, false, false, false
                WHERE EXISTS (SELECT 1 FROM grade_handicap)
                  AND NOT EXISTS (SELECT 1 FROM grade_handicap WHERE denumire ILIKE '%invalid%');
                """);

            // Rândul notei contabile pentru vărsământ, ca în șablon, la spitalele care au deja rânduri și nu îl au.
            migrationBuilder.Sql("""
                INSERT INTO note_contabile_randuri (id, ordine, explicatie, cont_debit, cont_credit, articol_bugetar, sume, activ)
                SELECT (SELECT max(id) + 1 FROM note_contabile_randuri), (SELECT max(ordine) + 10 FROM note_contabile_randuri),
                       'Angajator – vărsământ pentru persoanele cu handicap neîncadrate', '635.01.00', '446.01.00', '59.40',
                       '["FondHandicap"]'::jsonb, true
                WHERE EXISTS (SELECT 1 FROM note_contabile_randuri)
                  AND NOT EXISTS (SELECT 1 FROM note_contabile_randuri WHERE sume @> '["FondHandicap"]'::jsonb);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM parametri_legali
                WHERE cod IN ('FondHandicapProcentAngajati', 'FondHandicapPragAngajati', 'FondHandicapProcentSalariuMinim');
                """);
        }
    }
}
