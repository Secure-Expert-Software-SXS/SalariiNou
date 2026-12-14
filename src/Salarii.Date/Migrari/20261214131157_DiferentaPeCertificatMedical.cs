using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class DiferentaPeCertificatMedical : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "diferenta_luna_anterioara_asigurari",
                table: "certificate_medicale",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "diferenta_luna_anterioara_unitate",
                table: "certificate_medicale",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "diferenta_luna_anterioara_asigurari",
                table: "certificate_medicale");

            migrationBuilder.DropColumn(
                name: "diferenta_luna_anterioara_unitate",
                table: "certificate_medicale");
        }
    }
}
