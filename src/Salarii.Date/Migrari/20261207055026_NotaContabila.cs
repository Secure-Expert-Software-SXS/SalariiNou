using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class NotaContabila : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "note_contabile_randuri",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    ordine = table.Column<int>(type: "integer", nullable: false),
                    explicatie = table.Column<string>(type: "text", nullable: false),
                    cont_debit = table.Column<string>(type: "text", nullable: false),
                    cont_credit = table.Column<string>(type: "text", nullable: false),
                    articol_bugetar = table.Column<string>(type: "text", nullable: false),
                    sume = table.Column<string>(type: "jsonb", nullable: false),
                    activ = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_note_contabile_randuri", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "note_contabile_randuri");
        }
    }
}
