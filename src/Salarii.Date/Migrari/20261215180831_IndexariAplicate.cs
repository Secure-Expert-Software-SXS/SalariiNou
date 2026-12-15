using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class IndexariAplicate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "indexari",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    data = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    utilizator = table.Column<string>(type: "text", nullable: false),
                    de_la = table.Column<DateOnly>(type: "date", nullable: false),
                    descriere = table.Column<string>(type: "text", nullable: false),
                    inainte = table.Column<string>(type: "jsonb", nullable: false),
                    dupa = table.Column<string>(type: "jsonb", nullable: false),
                    anulata_la = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_indexari", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "indexari");
        }
    }
}
