using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class SumePlatiteAnterior : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sume_platite_anterior",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    luna = table.Column<DateOnly>(type: "date", nullable: false),
                    sursa = table.Column<string>(type: "text", nullable: false),
                    data_incarcarii = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    venit_brut = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    cas = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    cass = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    impozit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    total_retineri = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    de_plata = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    sindicat = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    deducere_personala = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sume_platite_anterior", x => x.id);
                    table.ForeignKey(
                        name: "FK_sume_platite_anterior_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sume_platite_anterior_contract_id_luna",
                table: "sume_platite_anterior",
                columns: new[] { "contract_id", "luna" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sume_platite_anterior");
        }
    }
}
