using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Salarii.Catalog.Migrari
{
    /// <inheritdoc />
    public partial class Initiala : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "jurnal_audit",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    data = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    utilizator = table.Column<string>(type: "text", nullable: false),
                    tabel = table.Column<string>(type: "text", nullable: false),
                    cheie = table.Column<string>(type: "text", nullable: false),
                    operatie = table.Column<string>(type: "text", nullable: false),
                    valori_vechi = table.Column<string>(type: "jsonb", nullable: true),
                    valori_noi = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jurnal_audit", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roluri",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roluri", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "spitale",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cod = table.Column<string>(type: "text", nullable: false),
                    nume = table.Column<string>(type: "text", nullable: false),
                    cui = table.Column<string>(type: "text", nullable: false),
                    adresa = table.Column<string>(type: "text", nullable: false),
                    nume_baza_date = table.Column<string>(type: "text", nullable: false),
                    activ = table.Column<bool>(type: "boolean", nullable: false),
                    data_creare = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    data_dezactivare = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_spitale", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roluri_revendicari",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    role_id = table.Column<string>(type: "text", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roluri_revendicari", x => x.id);
                    table.ForeignKey(
                        name: "FK_roluri_revendicari_roluri_role_id",
                        column: x => x.role_id,
                        principalTable: "roluri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "utilizatori",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    spital_id = table.Column<long>(type: "bigint", nullable: true),
                    nume_complet = table.Column<string>(type: "text", nullable: false),
                    user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    security_stamp = table.Column<string>(type: "text", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_utilizatori", x => x.id);
                    table.ForeignKey(
                        name: "FK_utilizatori_spitale_spital_id",
                        column: x => x.spital_id,
                        principalTable: "spitale",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "utilizatori_autentificari_externe",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    provider_key = table.Column<string>(type: "text", nullable: false),
                    provider_display_name = table.Column<string>(type: "text", nullable: true),
                    user_id = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_utilizatori_autentificari_externe", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "FK_utilizatori_autentificari_externe_utilizatori_user_id",
                        column: x => x.user_id,
                        principalTable: "utilizatori",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "utilizatori_coduri",
                columns: table => new
                {
                    user_id = table.Column<string>(type: "text", nullable: false),
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_utilizatori_coduri", x => new { x.user_id, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "FK_utilizatori_coduri_utilizatori_user_id",
                        column: x => x.user_id,
                        principalTable: "utilizatori",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "utilizatori_revendicari",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<string>(type: "text", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_utilizatori_revendicari", x => x.id);
                    table.ForeignKey(
                        name: "FK_utilizatori_revendicari_utilizatori_user_id",
                        column: x => x.user_id,
                        principalTable: "utilizatori",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "utilizatori_roluri",
                columns: table => new
                {
                    user_id = table.Column<string>(type: "text", nullable: false),
                    role_id = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_utilizatori_roluri", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "FK_utilizatori_roluri_roluri_role_id",
                        column: x => x.role_id,
                        principalTable: "roluri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_utilizatori_roluri_utilizatori_user_id",
                        column: x => x.user_id,
                        principalTable: "utilizatori",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_jurnal_audit_data",
                table: "jurnal_audit",
                column: "data");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "roluri",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_roluri_revendicari_role_id",
                table: "roluri_revendicari",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_spitale_cod",
                table: "spitale",
                column: "cod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_spitale_nume_baza_date",
                table: "spitale",
                column: "nume_baza_date",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "utilizatori",
                column: "normalized_email");

            migrationBuilder.CreateIndex(
                name: "IX_utilizatori_spital_id",
                table: "utilizatori",
                column: "spital_id");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "utilizatori",
                column: "normalized_user_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilizatori_autentificari_externe_user_id",
                table: "utilizatori_autentificari_externe",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_utilizatori_revendicari_user_id",
                table: "utilizatori_revendicari",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_utilizatori_roluri_role_id",
                table: "utilizatori_roluri",
                column: "role_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "jurnal_audit");

            migrationBuilder.DropTable(
                name: "roluri_revendicari");

            migrationBuilder.DropTable(
                name: "utilizatori_autentificari_externe");

            migrationBuilder.DropTable(
                name: "utilizatori_coduri");

            migrationBuilder.DropTable(
                name: "utilizatori_revendicari");

            migrationBuilder.DropTable(
                name: "utilizatori_roluri");

            migrationBuilder.DropTable(
                name: "roluri");

            migrationBuilder.DropTable(
                name: "utilizatori");

            migrationBuilder.DropTable(
                name: "spitale");
        }
    }
}
