using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class SalariuMartie2018 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "salariu_martie2018",
                table: "contracte_incadrari",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Spitalele importate aveau valoarea între valorile de referință ale contractului: trece la încadrări
            // (programul vechi o ținea pe fișă, deci aceeași valoare pe toate încadrările contractului).
            migrationBuilder.Sql(
                "UPDATE contracte_incadrari i SET salariu_martie2018 = v.valoare FROM valori_referinta v " +
                "WHERE v.contract_id = i.contract_id AND upper(trim(v.cod)) = 'SALT201803';");
            migrationBuilder.Sql("DELETE FROM valori_referinta WHERE upper(trim(cod)) = 'SALT201803';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "INSERT INTO valori_referinta (contract_id, cod, valoare) SELECT DISTINCT ON (contract_id) contract_id, 'SALT201803', " +
                "salariu_martie2018 FROM contracte_incadrari WHERE salariu_martie2018 <> 0 ORDER BY contract_id, valabil_de_la DESC;");

            migrationBuilder.DropColumn(
                name: "salariu_martie2018",
                table: "contracte_incadrari");
        }
    }
}
