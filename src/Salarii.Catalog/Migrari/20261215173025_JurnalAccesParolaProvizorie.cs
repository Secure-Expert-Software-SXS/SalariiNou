using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Salarii.Catalog.Migrari
{
    /// <inheritdoc />
    public partial class JurnalAccesParolaProvizorie : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "parola_provizorie_de_la",
                table: "utilizatori",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "jurnal_acces",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    data = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    utilizator = table.Column<string>(type: "text", nullable: false),
                    spital_id = table.Column<long>(type: "bigint", nullable: true),
                    adresa = table.Column<string>(type: "text", nullable: false),
                    actiune = table.Column<string>(type: "text", nullable: false),
                    detalii = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jurnal_acces", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_jurnal_acces_data",
                table: "jurnal_acces",
                column: "data");

            migrationBuilder.CreateIndex(
                name: "IX_jurnal_acces_spital_id_data",
                table: "jurnal_acces",
                columns: new[] { "spital_id", "data" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "jurnal_acces");

            migrationBuilder.DropColumn(
                name: "parola_provizorie_de_la",
                table: "utilizatori");
        }
    }
}
