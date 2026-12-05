using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class ConcediiMedicaleIntroducere : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "procent",
                table: "transe_concediu_medical",
                type: "numeric(9,4)",
                precision: 9,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "activ",
                table: "tipuri_concediu_medical",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "categorie",
                table: "tipuri_concediu_medical",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "luni_baza_calcul",
                table: "tipuri_concediu_medical",
                type: "integer",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddColumn<decimal>(
                name: "zile_concediu_medical",
                table: "rezultate_luna",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "zile_concediu_odihna",
                table: "rezultate_luna",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "zile_lucratoare_luna",
                table: "rezultate_luna",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "procente_concediu_medical",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cod_indemnizatie = table.Column<string>(type: "text", nullable: false),
                    valabil_de_la = table.Column<DateOnly>(type: "date", nullable: false),
                    valabil_pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    zile_de_la = table.Column<int>(type: "integer", nullable: false),
                    zile_pana_la = table.Column<int>(type: "integer", nullable: false),
                    procent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_procente_concediu_medical", x => x.id);
                });

            // Bazele existente (spitale din șablon sau importate înainte de această migrare): zilele din istoric se
            // iau din rezultatul complet păstrat (din programul vechi sau din motor), iar procentele și felul
            // concediilor medicale după codul de indemnizație, ca în programul vechi. Un import nou le ia direct.
            migrationBuilder.Sql("""
                UPDATE rezultate_luna SET
                    zile_lucratoare_luna = COALESCE((rezultat_complet->'Sume'->>'ORELUCRATO')::numeric, (rezultat_complet->>'ZileLucratoareLuna')::numeric, 0),
                    zile_concediu_odihna = COALESCE((rezultat_complet->'Sume'->>'ORECO')::numeric, (rezultat_complet->>'ZileConcediuOdihna')::numeric, 0),
                    zile_concediu_medical = COALESCE((rezultat_complet->'Sume'->>'ORECM')::numeric, (rezultat_complet->>'ZileCMPlatite')::numeric, 0);

                UPDATE transe_concediu_medical t SET procent = CASE
                        WHEN m.cod_indemnizatie = '04' AND t.zi_de_la >= 31 THEN 0.80
                        WHEN m.cod_indemnizatie IN ('01', '13', '15') THEN 0.75
                        WHEN m.cod_indemnizatie IN ('02', '03') THEN 0.80
                        WHEN m.cod_indemnizatie IN ('08', '09', '91') THEN 0.85
                        WHEN m.cod_indemnizatie IN ('10', '11') THEN 0.25
                        WHEN m.cod_indemnizatie IN ('04', '05', '06', '07', '12', '14', '51') THEN 1.00
                        ELSE 0 END
                FROM tipuri_concediu_medical m WHERE m.id = t.tip_concediu_medical_id;

                UPDATE tipuri_concediu_medical SET categorie = CASE cod_indemnizatie
                        WHEN '02' THEN 'AccidentMunca' WHEN '03' THEN 'AccidentMunca' WHEN '11' THEN 'AccidentMunca'
                        WHEN '05' THEN 'IncapacitateTemporaraMunca_BoalaInfectoContagioasa'
                        WHEN '06' THEN 'IncapacitateTemporaraMunca_Urgenta'
                        WHEN '07' THEN 'PrevenireImbolnavire_Carantina'
                        WHEN '08' THEN 'SarcinaLauzie'
                        WHEN '09' THEN 'IngrijireCopilBolnav' WHEN '91' THEN 'IngrijireCopilBolnav'
                        WHEN '10' THEN 'PrevenireImbolnavire'
                        WHEN '15' THEN 'RiscMaternal'
                        WHEN '51' THEN 'IncapacitateTemporaraMunca_BoalaInfectoContagioasaIzolare'
                        WHEN '' THEN ''
                        ELSE 'IncapacitateTemporaraMunca' END;

                INSERT INTO procente_concediu_medical (cod_indemnizatie, valabil_de_la, zile_de_la, zile_pana_la, procent)
                SELECT '01', DATE '2025-08-01', z.de, z.pana, z.procent
                FROM (VALUES (1, 7, 0.55), (8, 14, 0.65), (15, 9999, 0.75)) AS z(de, pana, procent)
                WHERE EXISTS (SELECT 1 FROM tipuri_concediu_medical);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "procente_concediu_medical");

            migrationBuilder.DropColumn(
                name: "procent",
                table: "transe_concediu_medical");

            migrationBuilder.DropColumn(
                name: "activ",
                table: "tipuri_concediu_medical");

            migrationBuilder.DropColumn(
                name: "categorie",
                table: "tipuri_concediu_medical");

            migrationBuilder.DropColumn(
                name: "luni_baza_calcul",
                table: "tipuri_concediu_medical");

            migrationBuilder.DropColumn(
                name: "zile_concediu_medical",
                table: "rezultate_luna");

            migrationBuilder.DropColumn(
                name: "zile_concediu_odihna",
                table: "rezultate_luna");

            migrationBuilder.DropColumn(
                name: "zile_lucratoare_luna",
                table: "rezultate_luna");
        }
    }
}
