using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class DateLunaRezultateAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ajutoare_deces",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    data = table.Column<DateOnly>(type: "date", nullable: true),
                    valoare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    cnp_decedat_criptat = table.Column<byte[]>(type: "bytea", nullable: true),
                    nume_decedat = table.Column<string>(type: "text", nullable: false),
                    nr_act = table.Column<string>(type: "text", nullable: false),
                    data_act = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ajutoare_deces", x => x.id);
                    table.ForeignKey(
                        name: "FK_ajutoare_deces_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "certificate_medicale",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_vechi = table.Column<long>(type: "bigint", nullable: true),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    tip_concediu_medical_id = table.Column<long>(type: "bigint", nullable: false),
                    luna_plata = table.Column<DateOnly>(type: "date", nullable: true),
                    de_la = table.Column<DateOnly>(type: "date", nullable: true),
                    pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    plata_de_la = table.Column<DateOnly>(type: "date", nullable: true),
                    plata_pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    seria = table.Column<string>(type: "text", nullable: false),
                    numar = table.Column<string>(type: "text", nullable: false),
                    nr_certificat = table.Column<long>(type: "bigint", nullable: false),
                    data_certificat = table.Column<DateOnly>(type: "date", nullable: true),
                    initial = table.Column<bool>(type: "boolean", nullable: false),
                    serie_initial = table.Column<string>(type: "text", nullable: false),
                    numar_initial = table.Column<string>(type: "text", nullable: false),
                    cod_indemnizatie = table.Column<string>(type: "text", nullable: false),
                    cod_diagnostic = table.Column<string>(type: "text", nullable: false),
                    cod_urgenta = table.Column<string>(type: "text", nullable: false),
                    cod_boala_contagioasa = table.Column<string>(type: "text", nullable: false),
                    urgenta = table.Column<bool>(type: "boolean", nullable: false),
                    itm_dsp = table.Column<bool>(type: "boolean", nullable: false),
                    cnp_copil_criptat = table.Column<byte[]>(type: "bytea", nullable: true),
                    loc_prescriere = table.Column<int>(type: "integer", nullable: false),
                    nr_aviz_medic_expert = table.Column<string>(type: "text", nullable: false),
                    nume_medic = table.Column<string>(type: "text", nullable: false),
                    prescris_in_spital = table.Column<bool>(type: "boolean", nullable: false),
                    prescris_in_ambulatoriu = table.Column<bool>(type: "boolean", nullable: false),
                    prescris_pns = table.Column<bool>(type: "boolean", nullable: false),
                    sectie_spital = table.Column<string>(type: "text", nullable: false),
                    nr_zile = table.Column<int>(type: "integer", nullable: false),
                    nr_total_zile = table.Column<int>(type: "integer", nullable: false),
                    zile_initiale = table.Column<int>(type: "integer", nullable: false),
                    zile_lucratoare = table.Column<int>(type: "integer", nullable: false),
                    total_zile_lucratoare = table.Column<int>(type: "integer", nullable: false),
                    procent_indemnizatie = table.Column<int>(type: "integer", nullable: false),
                    media_brut = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    baza_calcul = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    zile_baza_calcul = table.Column<int>(type: "integer", nullable: false),
                    medie_zilnica_baza = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    indemnizatie_zilnica = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    retinere_prima_zi = table.Column<int>(type: "integer", nullable: false),
                    motiv_neretinere_zi1 = table.Column<string>(type: "text", nullable: false),
                    data_start_sume = table.Column<DateOnly>(type: "date", nullable: true),
                    data_sfarsit_sume = table.Column<DateOnly>(type: "date", nullable: true),
                    zile_angajator = table.Column<int>(type: "integer", nullable: false),
                    suma_angajator = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    zile_buget = table.Column<int>(type: "integer", nullable: false),
                    suma_buget = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    zile_faambp = table.Column<int>(type: "integer", nullable: false),
                    suma_faambp = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    zile_angajator_luna_anterioara = table.Column<int>(type: "integer", nullable: false),
                    suma_angajator_luna_anterioara = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    zile_buget_luna_anterioara = table.Column<int>(type: "integer", nullable: false),
                    suma_buget_luna_anterioara = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    zile_luna_curenta = table.Column<int>(type: "integer", nullable: false),
                    valoare_luna_curenta = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_certificate_medicale", x => x.id);
                    table.ForeignKey(
                        name: "FK_certificate_medicale_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_certificate_medicale_tipuri_concediu_medical_tip_concediu_m~",
                        column: x => x.tip_concediu_medical_id,
                        principalTable: "tipuri_concediu_medical",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "concedii",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    tip_concediu_id = table.Column<long>(type: "bigint", nullable: false),
                    de_la = table.Column<DateOnly>(type: "date", nullable: true),
                    pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    nr_zile_lucratoare = table.Column<int>(type: "integer", nullable: false),
                    din_anul_trecut = table.Column<bool>(type: "boolean", nullable: false),
                    marca_inlocuitor = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_concedii", x => x.id);
                    table.ForeignKey(
                        name: "FK_concedii_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_concedii_tipuri_concediu_tip_concediu_id",
                        column: x => x.tip_concediu_id,
                        principalTable: "tipuri_concediu",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "garzi",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    tip_garda_id = table.Column<long>(type: "bigint", nullable: false),
                    data = table.Column<DateOnly>(type: "date", nullable: false),
                    nr_ore = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    valoare_suplimentara = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    nr_linii_oug63 = table.Column<int>(type: "integer", nullable: false),
                    specialitate_id = table.Column<int>(type: "integer", nullable: false),
                    nr_linie = table.Column<int>(type: "integer", nullable: false),
                    specialitate_linie_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_garzi", x => x.id);
                    table.ForeignKey(
                        name: "FK_garzi_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_garzi_tipuri_garda_tip_garda_id",
                        column: x => x.tip_garda_id,
                        principalTable: "tipuri_garda",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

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
                name: "luni",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    luna = table.Column<DateOnly>(type: "date", nullable: false),
                    inchisa = table.Column<bool>(type: "boolean", nullable: false),
                    data_inchiderii = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_luni", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ore_speciale",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    ordine = table.Column<int>(type: "integer", nullable: false),
                    de_la = table.Column<DateOnly>(type: "date", nullable: true),
                    pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    ore150 = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    ore200 = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    ore300 = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    ore_noapte = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    ore_absente = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    zile_absente_nemotivate = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    zile_nelucrate = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    ore_penalizare = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    ore_duble = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    zile_repaos = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ore_speciale", x => x.id);
                    table.ForeignKey(
                        name: "FK_ore_speciale_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "probleme_luna",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    luna = table.Column<DateOnly>(type: "date", nullable: false),
                    marca = table.Column<long>(type: "bigint", nullable: false),
                    tip = table.Column<string>(type: "text", nullable: false),
                    mesaj = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_probleme_luna", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "retineri_contract",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    tip_retinere_id = table.Column<long>(type: "bigint", nullable: false),
                    ordine = table.Column<int>(type: "integer", nullable: false),
                    de_la = table.Column<DateOnly>(type: "date", nullable: true),
                    pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    act = table.Column<string>(type: "text", nullable: false),
                    valoare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    comision1 = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    comision2 = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    destinatie = table.Column<string>(type: "text", nullable: false),
                    destinatar = table.Column<string>(type: "text", nullable: false),
                    id_concediu = table.Column<long>(type: "bigint", nullable: false),
                    luna_retinere = table.Column<string>(type: "text", nullable: false),
                    mandat_postal = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_retineri_contract", x => x.id);
                    table.ForeignKey(
                        name: "FK_retineri_contract_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_retineri_contract_tipuri_retinere_tip_retinere_id",
                        column: x => x.tip_retinere_id,
                        principalTable: "tipuri_retinere",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rezultate_luna",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    luna = table.Column<DateOnly>(type: "date", nullable: false),
                    salariu_baza = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    venit_brut = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    baza_cas = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    cas = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    baza_cass = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    cass = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    somaj = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    venit_net = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    deducere_personala = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    baza_impozit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    impozit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    total_retineri = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    de_plata = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    suma_card = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    rest_plata = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    rezultat_complet = table.Column<string>(type: "jsonb", nullable: false),
                    versiune_motor = table.Column<string>(type: "text", nullable: false),
                    data_calcul = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rezultate_luna", x => x.id);
                    table.ForeignKey(
                        name: "FK_rezultate_luna_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tipuri_prima",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    suma_bruta = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipuri_prima", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "valori_luna",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    luna = table.Column<DateOnly>(type: "date", nullable: false),
                    activ = table.Column<bool>(type: "boolean", nullable: false),
                    vechime_ani = table.Column<int>(type: "integer", nullable: false),
                    vechime_luni = table.Column<int>(type: "integer", nullable: false),
                    spor_vechime_recalculat = table.Column<bool>(type: "boolean", nullable: false),
                    salariu_incadrare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    prima2 = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    premii = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    diferente = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    diferente_net = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    diferenta_c_m_unitate = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    diferenta_c_m_asigurari = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    sum_cmp1802 = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    co_platit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    procent_spor_suplimentar = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    spor_suplimentar_fix = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    norma_hrana_manuala = table.Column<bool>(type: "boolean", nullable: false),
                    norma_hrana = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    bonuri_manual = table.Column<bool>(type: "boolean", nullable: false),
                    nr_bonuri_manual = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    drept_bonuri = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    impozit_diferenta = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    impozit_norma_hrana_suplimentar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    impozit_bonuri_suplimentar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    suma_card = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    diferente_bursa = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_valori_luna", x => x.id);
                    table.ForeignKey(
                        name: "FK_valori_luna_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "valori_referinta",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    cod = table.Column<string>(type: "text", nullable: false),
                    valoare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_valori_referinta", x => x.id);
                    table.ForeignKey(
                        name: "FK_valori_referinta_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "prime",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    tip_prima_id = table.Column<long>(type: "bigint", nullable: false),
                    data = table.Column<DateOnly>(type: "date", nullable: true),
                    valoare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    id_concediu = table.Column<long>(type: "bigint", nullable: false),
                    luna_retinere = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_prime", x => x.id);
                    table.ForeignKey(
                        name: "FK_prime_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_prime_tipuri_prima_tip_prima_id",
                        column: x => x.tip_prima_id,
                        principalTable: "tipuri_prima",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ajutoare_deces_contract_id",
                table: "ajutoare_deces",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_certificate_medicale_contract_id_luna_plata",
                table: "certificate_medicale",
                columns: new[] { "contract_id", "luna_plata" });

            migrationBuilder.CreateIndex(
                name: "IX_certificate_medicale_tip_concediu_medical_id",
                table: "certificate_medicale",
                column: "tip_concediu_medical_id");

            migrationBuilder.CreateIndex(
                name: "IX_concedii_contract_id",
                table: "concedii",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_concedii_tip_concediu_id",
                table: "concedii",
                column: "tip_concediu_id");

            migrationBuilder.CreateIndex(
                name: "IX_garzi_contract_id_data",
                table: "garzi",
                columns: new[] { "contract_id", "data" });

            migrationBuilder.CreateIndex(
                name: "IX_garzi_tip_garda_id",
                table: "garzi",
                column: "tip_garda_id");

            migrationBuilder.CreateIndex(
                name: "IX_jurnal_audit_data",
                table: "jurnal_audit",
                column: "data");

            migrationBuilder.CreateIndex(
                name: "IX_jurnal_audit_tabel_cheie",
                table: "jurnal_audit",
                columns: new[] { "tabel", "cheie" });

            migrationBuilder.CreateIndex(
                name: "IX_luni_luna",
                table: "luni",
                column: "luna",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ore_speciale_contract_id",
                table: "ore_speciale",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_prime_contract_id",
                table: "prime",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_prime_tip_prima_id",
                table: "prime",
                column: "tip_prima_id");

            migrationBuilder.CreateIndex(
                name: "IX_probleme_luna_luna",
                table: "probleme_luna",
                column: "luna");

            migrationBuilder.CreateIndex(
                name: "IX_retineri_contract_contract_id",
                table: "retineri_contract",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_retineri_contract_tip_retinere_id",
                table: "retineri_contract",
                column: "tip_retinere_id");

            migrationBuilder.CreateIndex(
                name: "IX_rezultate_luna_contract_id_luna",
                table: "rezultate_luna",
                columns: new[] { "contract_id", "luna" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_valori_luna_contract_id_luna",
                table: "valori_luna",
                columns: new[] { "contract_id", "luna" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_valori_referinta_contract_id_cod",
                table: "valori_referinta",
                columns: new[] { "contract_id", "cod" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ajutoare_deces");

            migrationBuilder.DropTable(
                name: "certificate_medicale");

            migrationBuilder.DropTable(
                name: "concedii");

            migrationBuilder.DropTable(
                name: "garzi");

            migrationBuilder.DropTable(
                name: "jurnal_audit");

            migrationBuilder.DropTable(
                name: "luni");

            migrationBuilder.DropTable(
                name: "ore_speciale");

            migrationBuilder.DropTable(
                name: "prime");

            migrationBuilder.DropTable(
                name: "probleme_luna");

            migrationBuilder.DropTable(
                name: "retineri_contract");

            migrationBuilder.DropTable(
                name: "rezultate_luna");

            migrationBuilder.DropTable(
                name: "valori_luna");

            migrationBuilder.DropTable(
                name: "valori_referinta");

            migrationBuilder.DropTable(
                name: "tipuri_prima");
        }
    }
}
