using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class DataInceputCertificatInitial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "data_inceput_initial",
                table: "certificate_medicale",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "data_inceput_initial",
                table: "certificate_medicale");
        }
    }
}
