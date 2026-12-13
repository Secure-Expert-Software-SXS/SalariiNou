using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class DeclaratiiD112 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "declaratii_unice",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    luna = table.Column<DateOnly>(type: "date", nullable: false),
                    rectificativa = table.Column<bool>(type: "boolean", nullable: false),
                    tip_rec = table.Column<int>(type: "integer", nullable: true),
                    data = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    utilizator = table.Column<string>(type: "text", nullable: false),
                    nume_fisier = table.Column<string>(type: "text", nullable: false),
                    total_plata = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    obligatii = table.Column<string>(type: "jsonb", nullable: false),
                    asigurati = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_declaratii_unice", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_declaratii_unice_luna",
                table: "declaratii_unice",
                column: "luna");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "declaratii_unice");
        }
    }
}
