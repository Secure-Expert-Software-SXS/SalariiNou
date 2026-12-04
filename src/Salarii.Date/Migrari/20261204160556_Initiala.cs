using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Salarii.Date.Migrari
{
    /// <inheritdoc />
    public partial class Initiala : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "banci",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    nume = table.Column<string>(type: "text", nullable: false),
                    card = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_banci", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "calendar",
                columns: table => new
                {
                    data = table.Column<DateOnly>(type: "date", nullable: false),
                    lucratoare = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_calendar", x => x.data);
                });

            migrationBuilder.CreateTable(
                name: "functii",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    conducere = table.Column<bool>(type: "boolean", nullable: false),
                    umf = table.Column<bool>(type: "boolean", nullable: false),
                    nivel_studii = table.Column<int>(type: "integer", nullable: false),
                    tip_angajat_oug63 = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_functii", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "gradatii",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    tip = table.Column<int>(type: "integer", nullable: false),
                    numar = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gradatii", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "grade",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    tip = table.Column<int>(type: "integer", nullable: false),
                    numar = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grade", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "grade_handicap",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    inclus_fond_handicap = table.Column<bool>(type: "boolean", nullable: false),
                    scutit_impozit = table.Column<bool>(type: "boolean", nullable: false),
                    scutit_cas = table.Column<bool>(type: "boolean", nullable: false),
                    scutit_cass = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grade_handicap", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "grila_impozit",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    valabil_de_la = table.Column<DateOnly>(type: "date", nullable: false),
                    valabil_pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    venit_de_la = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    venit_pana_la = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    procent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grila_impozit", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "grila_vechime",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    valabil_de_la = table.Column<DateOnly>(type: "date", nullable: false),
                    valabil_pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    ordine = table.Column<int>(type: "integer", nullable: false),
                    ani_de_la = table.Column<int>(type: "integer", nullable: false),
                    ani_pana_la = table.Column<int>(type: "integer", nullable: false),
                    procent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    procent_inclus_in_salariu = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    gradatie_id = table.Column<int>(type: "integer", nullable: false),
                    grad_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grila_vechime", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "locuri_munca",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    ordine = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_locuri_munca", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ore_lunare_garda",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ore_pe_zi = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    ore_luna = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ore_lunare_garda", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "parametri_legali",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cod = table.Column<string>(type: "text", nullable: false),
                    valabil_de_la = table.Column<DateOnly>(type: "date", nullable: false),
                    valabil_pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    valoare = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parametri_legali", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "regimuri_lucru",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    descriere = table.Column<string>(type: "text", nullable: false),
                    ore_pe_zi = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    salariu8_ore = table.Column<bool>(type: "boolean", nullable: false),
                    norma = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    salariu_intreg_la_timp_partial = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_regimuri_lucru", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "setari",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    numar = table.Column<int>(type: "integer", nullable: false),
                    descriere = table.Column<string>(type: "text", nullable: false),
                    valabil_de_la = table.Column<DateOnly>(type: "date", nullable: false),
                    valabil_pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    valoare_numerica = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    valoare_text = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_setari", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sindicate",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    formula = table.Column<string>(type: "text", nullable: false),
                    plafon = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sindicate", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sporuri",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    abreviere = table.Column<string>(type: "text", nullable: false),
                    tip = table.Column<int>(type: "integer", nullable: false),
                    mod_calcul = table.Column<string>(type: "text", nullable: false),
                    procent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    valoare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    intra_in_salariul_de_baza = table.Column<bool>(type: "boolean", nullable: false),
                    anulat_de_spor_covid = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sporuri", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipuri_bursa",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    valori_prestabilite = table.Column<bool>(type: "boolean", nullable: false),
                    valoare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    plafon = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    se_acorda = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipuri_bursa", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipuri_concediu",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    categorie = table.Column<int>(type: "integer", nullable: false),
                    platit = table.Column<bool>(type: "boolean", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipuri_concediu", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipuri_concediu_medical",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    cod_indemnizatie = table.Column<string>(type: "text", nullable: false),
                    bass = table.Column<bool>(type: "boolean", nullable: false),
                    faambp = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipuri_concediu_medical", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipuri_garda",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    procent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    formula_baza = table.Column<string>(type: "text", nullable: false),
                    ore_baza = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipuri_garda", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipuri_retinere",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    denumire = table.Column<string>(type: "text", nullable: false),
                    mod_calcul = table.Column<string>(type: "text", nullable: false),
                    procent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    avans = table.Column<bool>(type: "boolean", nullable: false),
                    avans_concediu = table.Column<bool>(type: "boolean", nullable: false),
                    tip = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipuri_retinere", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "persoane",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cnp_criptat = table.Column<byte[]>(type: "bytea", nullable: false),
                    cnp_amprenta = table.Column<byte[]>(type: "bytea", nullable: false),
                    nume = table.Column<string>(type: "text", nullable: false),
                    prenume = table.Column<string>(type: "text", nullable: false),
                    nume_anterior = table.Column<string>(type: "text", nullable: false),
                    initiala = table.Column<string>(type: "text", nullable: false),
                    sex = table.Column<string>(type: "text", nullable: false),
                    serie_act_identitate = table.Column<string>(type: "text", nullable: false),
                    act_eliberat_de = table.Column<string>(type: "text", nullable: false),
                    data_act_identitate = table.Column<DateOnly>(type: "date", nullable: true),
                    strada = table.Column<string>(type: "text", nullable: false),
                    numar = table.Column<string>(type: "text", nullable: false),
                    bloc = table.Column<string>(type: "text", nullable: false),
                    scara = table.Column<string>(type: "text", nullable: false),
                    etaj = table.Column<string>(type: "text", nullable: false),
                    apartament = table.Column<string>(type: "text", nullable: false),
                    localitate = table.Column<string>(type: "text", nullable: false),
                    judet = table.Column<string>(type: "text", nullable: false),
                    oficiu_postal = table.Column<string>(type: "text", nullable: false),
                    telefon = table.Column<string>(type: "text", nullable: false),
                    pensionar = table.Column<bool>(type: "boolean", nullable: false),
                    grad_handicap_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_persoane", x => x.id);
                    table.ForeignKey(
                        name: "FK_persoane_grade_handicap_grad_handicap_id",
                        column: x => x.grad_handicap_id,
                        principalTable: "grade_handicap",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "plafonari_sporuri",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    spor_id = table.Column<long>(type: "bigint", nullable: false),
                    valabil_de_la = table.Column<DateOnly>(type: "date", nullable: true),
                    valabil_pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    suma_bruta = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plafonari_sporuri", x => x.id);
                    table.ForeignKey(
                        name: "FK_plafonari_sporuri_sporuri_spor_id",
                        column: x => x.spor_id,
                        principalTable: "sporuri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "transe_concediu_medical",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tip_concediu_medical_id = table.Column<long>(type: "bigint", nullable: false),
                    zi_de_la = table.Column<int>(type: "integer", nullable: false),
                    zi_pana_la = table.Column<int>(type: "integer", nullable: false),
                    tip_zile = table.Column<string>(type: "text", nullable: false),
                    platit_de = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transe_concediu_medical", x => x.id);
                    table.ForeignKey(
                        name: "FK_transe_concediu_medical_tipuri_concediu_medical_tip_concedi~",
                        column: x => x.tip_concediu_medical_id,
                        principalTable: "tipuri_concediu_medical",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "contracte",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    persoana_id = table.Column<long>(type: "bigint", nullable: false),
                    marca = table.Column<long>(type: "bigint", nullable: false),
                    nr_contract = table.Column<long>(type: "bigint", nullable: false),
                    tip_contract = table.Column<string>(type: "text", nullable: false),
                    tip_loc_munca = table.Column<string>(type: "text", nullable: false),
                    data_angajare = table.Column<DateOnly>(type: "date", nullable: true),
                    data_incetare = table.Column<DateOnly>(type: "date", nullable: true),
                    temporar = table.Column<bool>(type: "boolean", nullable: false),
                    sursa_finantare = table.Column<string>(type: "text", nullable: false),
                    casa_asigurari = table.Column<string>(type: "text", nullable: false),
                    vechime_la_data = table.Column<DateOnly>(type: "date", nullable: true),
                    vechime_ani = table.Column<int>(type: "integer", nullable: false),
                    vechime_luni = table.Column<int>(type: "integer", nullable: false),
                    vechime_zile = table.Column<int>(type: "integer", nullable: false),
                    banca_id = table.Column<long>(type: "bigint", nullable: true),
                    sucursala = table.Column<string>(type: "text", nullable: false),
                    nr_card = table.Column<string>(type: "text", nullable: false),
                    membru_sindicat = table.Column<bool>(type: "boolean", nullable: false),
                    sindicat_id = table.Column<long>(type: "bigint", nullable: true),
                    fara_impozit = table.Column<bool>(type: "boolean", nullable: false),
                    venit_brut_depaseste_minim = table.Column<bool>(type: "boolean", nullable: false),
                    fara_bonuri = table.Column<bool>(type: "boolean", nullable: false),
                    tip_bursa_id = table.Column<long>(type: "bigint", nullable: true),
                    cod_rezident = table.Column<string>(type: "text", nullable: false),
                    an_studiu = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contracte", x => x.id);
                    table.ForeignKey(
                        name: "FK_contracte_banci_banca_id",
                        column: x => x.banca_id,
                        principalTable: "banci",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contracte_persoane_persoana_id",
                        column: x => x.persoana_id,
                        principalTable: "persoane",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_contracte_sindicate_sindicat_id",
                        column: x => x.sindicat_id,
                        principalTable: "sindicate",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contracte_tipuri_bursa_tip_bursa_id",
                        column: x => x.tip_bursa_id,
                        principalTable: "tipuri_bursa",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "persoane_intretinere",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    persoana_id = table.Column<long>(type: "bigint", nullable: false),
                    nume = table.Column<string>(type: "text", nullable: false),
                    prenume = table.Column<string>(type: "text", nullable: false),
                    cnp_criptat = table.Column<byte[]>(type: "bytea", nullable: false),
                    tip = table.Column<string>(type: "text", nullable: false),
                    in_intretinere = table.Column<bool>(type: "boolean", nullable: false),
                    la_scoala = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_persoane_intretinere", x => x.id);
                    table.ForeignKey(
                        name: "FK_persoane_intretinere_persoane_persoana_id",
                        column: x => x.persoana_id,
                        principalTable: "persoane",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "contracte_incadrari",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    valabil_de_la = table.Column<DateOnly>(type: "date", nullable: false),
                    valabil_pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    functie_id = table.Column<long>(type: "bigint", nullable: true),
                    denumire_functie = table.Column<string>(type: "text", nullable: false),
                    loc_munca_id = table.Column<long>(type: "bigint", nullable: true),
                    regim_lucru_id = table.Column<long>(type: "bigint", nullable: true),
                    ore_regim_lucru = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    salariu8_ore = table.Column<bool>(type: "boolean", nullable: false),
                    grad_id = table.Column<int>(type: "integer", nullable: false),
                    gradatie_id = table.Column<int>(type: "integer", nullable: false),
                    tip_angajat_oug63 = table.Column<string>(type: "text", nullable: false),
                    specialitate = table.Column<string>(type: "text", nullable: false),
                    grad = table.Column<string>(type: "text", nullable: false),
                    functionar = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contracte_incadrari", x => x.id);
                    table.ForeignKey(
                        name: "FK_contracte_incadrari_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_contracte_incadrari_functii_functie_id",
                        column: x => x.functie_id,
                        principalTable: "functii",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contracte_incadrari_locuri_munca_loc_munca_id",
                        column: x => x.loc_munca_id,
                        principalTable: "locuri_munca",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contracte_incadrari_regimuri_lucru_regim_lucru_id",
                        column: x => x.regim_lucru_id,
                        principalTable: "regimuri_lucru",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "salarii_tarifare",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    ordine = table.Column<int>(type: "integer", nullable: false),
                    valabil_de_la = table.Column<DateOnly>(type: "date", nullable: true),
                    valabil_pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    valoare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salarii_tarifare", x => x.id);
                    table.ForeignKey(
                        name: "FK_salarii_tarifare_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sporuri_acordate",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    spor_id = table.Column<long>(type: "bigint", nullable: false),
                    ordine = table.Column<int>(type: "integer", nullable: false),
                    valabil_de_la = table.Column<DateOnly>(type: "date", nullable: true),
                    valabil_pana_la = table.Column<DateOnly>(type: "date", nullable: true),
                    valoare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    nr_ore = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sporuri_acordate", x => x.id);
                    table.ForeignKey(
                        name: "FK_sporuri_acordate_contracte_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracte",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_sporuri_acordate_sporuri_spor_id",
                        column: x => x.spor_id,
                        principalTable: "sporuri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_contracte_banca_id",
                table: "contracte",
                column: "banca_id");

            migrationBuilder.CreateIndex(
                name: "IX_contracte_marca",
                table: "contracte",
                column: "marca",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contracte_persoana_id",
                table: "contracte",
                column: "persoana_id");

            migrationBuilder.CreateIndex(
                name: "IX_contracte_sindicat_id",
                table: "contracte",
                column: "sindicat_id");

            migrationBuilder.CreateIndex(
                name: "IX_contracte_tip_bursa_id",
                table: "contracte",
                column: "tip_bursa_id");

            migrationBuilder.CreateIndex(
                name: "IX_contracte_incadrari_contract_id",
                table: "contracte_incadrari",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_contracte_incadrari_functie_id",
                table: "contracte_incadrari",
                column: "functie_id");

            migrationBuilder.CreateIndex(
                name: "IX_contracte_incadrari_loc_munca_id",
                table: "contracte_incadrari",
                column: "loc_munca_id");

            migrationBuilder.CreateIndex(
                name: "IX_contracte_incadrari_regim_lucru_id",
                table: "contracte_incadrari",
                column: "regim_lucru_id");

            migrationBuilder.CreateIndex(
                name: "IX_parametri_legali_cod_valabil_de_la",
                table: "parametri_legali",
                columns: new[] { "cod", "valabil_de_la" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_persoane_cnp_amprenta",
                table: "persoane",
                column: "cnp_amprenta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_persoane_grad_handicap_id",
                table: "persoane",
                column: "grad_handicap_id");

            migrationBuilder.CreateIndex(
                name: "IX_persoane_intretinere_persoana_id",
                table: "persoane_intretinere",
                column: "persoana_id");

            migrationBuilder.CreateIndex(
                name: "IX_plafonari_sporuri_spor_id",
                table: "plafonari_sporuri",
                column: "spor_id");

            migrationBuilder.CreateIndex(
                name: "IX_salarii_tarifare_contract_id",
                table: "salarii_tarifare",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_setari_numar_valabil_de_la",
                table: "setari",
                columns: new[] { "numar", "valabil_de_la" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sporuri_acordate_contract_id",
                table: "sporuri_acordate",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_sporuri_acordate_spor_id",
                table: "sporuri_acordate",
                column: "spor_id");

            migrationBuilder.CreateIndex(
                name: "IX_transe_concediu_medical_tip_concediu_medical_id",
                table: "transe_concediu_medical",
                column: "tip_concediu_medical_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "calendar");

            migrationBuilder.DropTable(
                name: "contracte_incadrari");

            migrationBuilder.DropTable(
                name: "gradatii");

            migrationBuilder.DropTable(
                name: "grade");

            migrationBuilder.DropTable(
                name: "grila_impozit");

            migrationBuilder.DropTable(
                name: "grila_vechime");

            migrationBuilder.DropTable(
                name: "ore_lunare_garda");

            migrationBuilder.DropTable(
                name: "parametri_legali");

            migrationBuilder.DropTable(
                name: "persoane_intretinere");

            migrationBuilder.DropTable(
                name: "plafonari_sporuri");

            migrationBuilder.DropTable(
                name: "salarii_tarifare");

            migrationBuilder.DropTable(
                name: "setari");

            migrationBuilder.DropTable(
                name: "sporuri_acordate");

            migrationBuilder.DropTable(
                name: "tipuri_concediu");

            migrationBuilder.DropTable(
                name: "tipuri_garda");

            migrationBuilder.DropTable(
                name: "tipuri_retinere");

            migrationBuilder.DropTable(
                name: "transe_concediu_medical");

            migrationBuilder.DropTable(
                name: "functii");

            migrationBuilder.DropTable(
                name: "locuri_munca");

            migrationBuilder.DropTable(
                name: "regimuri_lucru");

            migrationBuilder.DropTable(
                name: "contracte");

            migrationBuilder.DropTable(
                name: "sporuri");

            migrationBuilder.DropTable(
                name: "tipuri_concediu_medical");

            migrationBuilder.DropTable(
                name: "banci");

            migrationBuilder.DropTable(
                name: "persoane");

            migrationBuilder.DropTable(
                name: "sindicate");

            migrationBuilder.DropTable(
                name: "tipuri_bursa");

            migrationBuilder.DropTable(
                name: "grade_handicap");
        }
    }
}
