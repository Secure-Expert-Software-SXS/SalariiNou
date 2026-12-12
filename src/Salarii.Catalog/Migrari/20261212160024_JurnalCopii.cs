using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Salarii.Catalog.Migrari
{
    /// <inheritdoc />
    public partial class JurnalCopii : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "jurnal_copii",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    data = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    fel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reusita = table.Column<bool>(type: "boolean", nullable: false),
                    fisier = table.Column<string>(type: "text", nullable: true),
                    octeti = table.Column<long>(type: "bigint", nullable: true),
                    mesaj = table.Column<string>(type: "text", nullable: true),
                    versiune = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jurnal_copii", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_jurnal_copii_data",
                table: "jurnal_copii",
                column: "data");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "jurnal_copii");
        }
    }
}
