using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class DeducereInParametri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bazele deja configurate primesc deducerea personală și suma neimpozabilă, care erau scrise în motor (aceleași
            // valori ca în șablonul național). O bază nouă, încă goală, le primește din șablon.
            migrationBuilder.Sql("""
                insert into parametri_legali (cod, valabil_de_la, valabil_pana_la, valoare)
                select v.cod, v.de_la, v.pana_la, v.valoare
                from (values
                    ('DeducereProcent0Persoane', date '2023-01-01', null, 20),
                    ('DeducereProcent1Persoana', date '2023-01-01', null, 25),
                    ('DeducereProcent2Persoane', date '2023-01-01', null, 30),
                    ('DeducereProcent3Persoane', date '2023-01-01', null, 35),
                    ('DeducereProcent4Persoane', date '2023-01-01', null, 45),
                    ('DeducerePasVenit', date '2023-01-01', null, 50),
                    ('DeducereScaderePeTransa', date '2023-01-01', null, 0.5),
                    ('DeducereVenitMaximPesteSalariuMinim', date '2023-01-01', null, 2000),
                    ('DeducereProcentTanar', date '2023-01-01', null, 15),
                    ('DeducereVarstaTanar', date '2023-01-01', null, 26),
                    ('DeducereCopilScoala', date '2023-01-01', null, 100),
                    ('DeducereVarstaCopil', date '2023-01-01', null, 18),
                    ('SumaNeimpozabilaSalariuMinim', date '2024-01-01', date '2024-06-30', 200),
                    ('SumaNeimpozabilaPlafonVenit', date '2024-01-01', date '2024-06-30', 4000),
                    ('SumaNeimpozabilaSalariuMinim', date '2024-07-01', date '2024-12-31', 300),
                    ('SumaNeimpozabilaPlafonVenit', date '2024-07-01', date '2024-12-31', 4000),
                    ('SumaNeimpozabilaFaraNormaHrana', date '2024-07-01', date '2024-12-31', 1)
                ) as v(cod, de_la, pana_la, valoare)
                where exists (select 1 from parametri_legali)
                on conflict (cod, valabil_de_la) do nothing;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                delete from parametri_legali where cod like 'Deducere%' or cod like 'SumaNeimpozabila%';
                """);
        }
    }
}
