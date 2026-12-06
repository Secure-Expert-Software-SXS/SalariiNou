using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <summary>
    /// Suma netaxabilă la salariul minim pentru 2025 și 2026 (OUG 156/2024 art. LXVI; structura D112 a ANAF, 07/2026),
    /// ca în șablonul național. Se adaugă doar la spitalele care au deja parametri (cele noi o primesc din șablon) și
    /// doar unde spitalul nu are deja o valoare pentru aceeași perioadă.
    /// </summary>
    public partial class SumaNetaxabila2025_2026 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO parametri_legali (cod, valabil_de_la, valabil_pana_la, valoare, adaugat_de_spital)
                SELECT v.cod, v.de_la, v.pana_la, v.valoare, false
                FROM (VALUES
                    ('SumaNeimpozabilaSalariuMinim', DATE '2025-01-01', DATE '2025-12-31', 300),
                    ('SumaNeimpozabilaPlafonVenit', DATE '2025-01-01', DATE '2025-12-31', 4300),
                    ('SumaNeimpozabilaFaraNormaHrana', DATE '2025-01-01', DATE '2025-12-31', 1),
                    ('SumaNeimpozabilaSalariuMinim', DATE '2026-01-01', DATE '2026-06-30', 300),
                    ('SumaNeimpozabilaPlafonVenit', DATE '2026-01-01', DATE '2026-06-30', 4300),
                    ('SumaNeimpozabilaFaraNormaHrana', DATE '2026-01-01', DATE '2026-06-30', 1),
                    ('SumaNeimpozabilaSalariuMinim', DATE '2026-07-01', DATE '2026-12-31', 200),
                    ('SumaNeimpozabilaPlafonVenit', DATE '2026-07-01', DATE '2026-12-31', 4600),
                    ('SumaNeimpozabilaFaraNormaHrana', DATE '2026-07-01', DATE '2026-12-31', 1)
                ) AS v(cod, de_la, pana_la, valoare)
                WHERE EXISTS (SELECT 1 FROM parametri_legali)
                  AND NOT EXISTS (
                      SELECT 1 FROM parametri_legali p
                      WHERE p.cod = v.cod
                        AND p.valabil_de_la <= v.pana_la
                        AND coalesce(p.valabil_pana_la, DATE '9999-12-31') >= v.de_la);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
