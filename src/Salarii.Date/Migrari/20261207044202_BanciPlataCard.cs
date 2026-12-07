using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class BanciPlataCard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "cod_iban",
                table: "banci",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "coloane_lista",
                table: "banci",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "cont_platitor",
                table: "banci",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "conventie",
                table: "banci",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "format_fisier",
                table: "banci",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "ListaExcel");

            // Băncile existente: lista Excel obișnuită (IBAN, nume, prenume, CNP, sumă) și codul din IBAN al băncilor
            // cunoscute (după nume). Formatul BCR se alege din Nomenclatoare, odată cu contul spitalului la BCR.
            migrationBuilder.Sql("""
                UPDATE banci SET coloane_lista = '[{"Titlu":"Cont IBAN","Camp":"Iban"},{"Titlu":"Nume","Camp":"Nume"},{"Titlu":"Prenume","Camp":"Prenume"},{"Titlu":"CNP","Camp":"Cnp"},{"Titlu":"Suma","Camp":"Suma"}]'::jsonb;
                UPDATE banci SET cod_iban = CASE
                    WHEN upper(nume) LIKE '%BCR%' OR upper(nume) LIKE '%COMERCIALA ROMANA%' THEN 'RNCB'
                    WHEN upper(nume) LIKE '%BRD%' THEN 'BRDE'
                    WHEN upper(nume) LIKE '%TRANSILVANIA%' THEN 'BTRL'
                    WHEN upper(nume) LIKE '%BANCPOST%' THEN 'BPOS'
                    WHEN upper(nume) LIKE '%RAIFFEISEN%' THEN 'RZBR'
                    WHEN upper(nume) LIKE 'ING%' THEN 'INGB'
                    WHEN upper(nume) LIKE '%FIRST%BANK%' THEN 'PIRB'
                    WHEN upper(nume) LIKE '%UNICREDIT%' THEN 'BACX'
                    WHEN upper(nume) LIKE '%BANCA ROMANEASCA%' THEN 'BRMA'
                    WHEN upper(nume) LIKE 'CEC%' THEN 'CECE'
                    WHEN upper(nume) LIKE '%CREDIT EUROPE%' THEN 'FNNB'
                    WHEN upper(nume) LIKE '%GARANTI%' THEN 'UGBI'
                    WHEN upper(nume) LIKE '%ALPHA%' THEN 'BUCU'
                    WHEN upper(nume) LIKE '%LIBRA%' THEN 'BREL'
                    WHEN upper(nume) LIKE '%OTP%' THEN 'OTPV'
                    WHEN upper(nume) LIKE '%TREZOR%' THEN 'TREZ'
                    ELSE '' END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cod_iban",
                table: "banci");

            migrationBuilder.DropColumn(
                name: "coloane_lista",
                table: "banci");

            migrationBuilder.DropColumn(
                name: "cont_platitor",
                table: "banci");

            migrationBuilder.DropColumn(
                name: "conventie",
                table: "banci");

            migrationBuilder.DropColumn(
                name: "format_fisier",
                table: "banci");
        }
    }
}
