using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Catalog.Migrari
{
    /// <inheritdoc />
    public partial class IncetareContract : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "data_export",
                table: "spitale",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "data_stergere",
                table: "spitale",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "data_export",
                table: "spitale");

            migrationBuilder.DropColumn(
                name: "data_stergere",
                table: "spitale");
        }
    }
}
