
## M01 rotunjirea la leu: jumătatea spre par (bancher) în loc de departe de zero
Fișier: src/Salarii.Calcul/Rotunjire.cs. Durată 205s. Sumar: ('498', '18', '479', '1')
PRINSĂ de 18 teste:
- Salarii.Teste.Calcul.CalculContributiiTeste.Cumul_de_functii_contributia_se_calculeaza_pe_totalul_persoanei
- Salarii.Teste.Calcul.CalculContributiiTeste.In_septembrie_2026_salariul_minim_cu_norma_intreaga_are_200_lei_netaxabili
- Salarii.Teste.Calcul.CalculLunaTeste.La_cumul_contractul_urmator_vede_contributiile_celui_anterior
- Salarii.Teste.Calcul.CalculSalariuBazaTeste.Rotunjirea_la_leu_e_cu_jumatatea_in_sus(valoare:
- Salarii.Teste.Calcul.FondHandicapTeste.Procentul_nu_se_rotunjeste_la_loc_intreg
- Salarii.Teste.Golden.ContributiiGoldenTeste.Somaj_CAS_si_CASS_identice_cu_programul_vechi
- Salarii.Teste.Golden.ContributiiGoldenTeste.Venit_net_deducere_si_impozit_identice_cu_programul_vechi
- Salarii.Teste.Golden.D112GoldenTeste.Asiguratii_si_sectiunea_A_ca_in_D112_veche
- Salarii.Teste.Golden.D112GoldenTeste.Cifrele_trec_verificarile_ANAF
- Salarii.Teste.Golden.D112GoldenTeste.Partea_angajatorului_ca_in_D112_veche
- Salarii.Teste.Golden.D112GoldenTeste.Sectiunea_B_ca_in_D112_veche
- Salarii.Teste.Golden.D112GoldenTeste.Sectiunea_E_ca_in_D112_veche
- Salarii.Teste.Golden.PlataGoldenTeste.Retineri_si_rest_de_plata_identice_cu_programul_vechi
- Salarii.Teste.Golden.SalariuBazaGoldenTeste.Concedii_platite_din_salariu_si_prime_identice_cu_programul_vechi
- Salarii.Teste.Golden.VenitBrutGoldenTeste.Norma_de_hrana_si_venitul_brut_identice_cu_programul_vechi
- Salarii.Teste.MultiSpital.ApiImportTeste.Arhiva_se_verifica_apoi_se_importa_intr_un_spital_gol
- Salarii.Teste.SpitalGol.SpitalGolTeste.De_la_spital_nou_la_statul_de_plata

## M02 CASS 9% în loc de 10% în șablonul național
Fișier: src/Salarii.Date/Sabloane/sablon-national.json. Durată 183s. Sumar: ('498', '3', '494', '1')
PRINSĂ de 3 teste:
- Salarii.Teste.Date.SablonNationalTeste.Un_spital_configurat_doar_din_sablon_are_parametrii_lunii
- Salarii.Teste.Date.SablonNationalTeste.Valorile_legale_sunt_cele_din_programul_vechi
- Salarii.Teste.SpitalGol.SpitalGolTeste.De_la_spital_nou_la_statul_de_plata

## M03 cumul: CAS-ul reținut pe celelalte contracte nu se mai scade
Fișier: src/Salarii.Calcul/CalculSalariu.Contributii.cs. Durată 187s. Sumar: ('498', '2', '495', '1')
PRINSĂ de 2 teste:
- Salarii.Teste.Calcul.CalculContributiiTeste.Cumul_de_functii_contributia_se_calculeaza_pe_totalul_persoanei
- Salarii.Teste.Calcul.CalculLunaTeste.La_cumul_contractul_urmator_vede_contributiile_celui_anterior

## M04 deducerea personală rotunjită în loc de trunchiată
Fișier: src/Salarii.Calcul/CalculSalariu.Contributii.cs. Durată 174s. Sumar: ('498', '20', '477', '1')
PRINSĂ de 20 teste:
- Salarii.Teste.Calcul.CalculContributiiTeste.Cotizatia_de_sindicat_a_membrului_scade_din_baza_de_impozit
- Salarii.Teste.Calcul.CalculContributiiTeste.Deducere_suplimentara_pentru_tineri_si_copii_la_scoala
- Salarii.Teste.Calcul.CalculContributiiTeste.Deducerea_personala_dupa_venit_si_persoane_in_intretinere(salariu:
- Salarii.Teste.Calcul.CalculContributiiTeste.Nemembrul_plateste_din_salariul_de_baza_al_lunii_dar_nu_scade_din_impozit
- Salarii.Teste.Calcul.CalculContributiiTeste.Retinerea_SMSR_e_deductibila_si_anuleaza_sindicatul
- Salarii.Teste.Calcul.CalculContributiiTeste.Salariu_obisnuit_CAS_CASS_deducere_si_impozit
- Salarii.Teste.Calcul.CalculPlataTeste.Norma_de_hrana_in_afara_brutului_se_plateste_separat_iar_impozitul_ei_se_retine
- Salarii.Teste.Golden.ContributiiGoldenTeste.Venit_net_deducere_si_impozit_identice_cu_programul_vechi
- Salarii.Teste.Golden.D112GoldenTeste.Partea_angajatorului_ca_in_D112_veche
- Salarii.Teste.Golden.D112GoldenTeste.Sectiunea_E_ca_in_D112_veche
- Salarii.Teste.Golden.PlataGoldenTeste.Retineri_si_rest_de_plata_identice_cu_programul_vechi
- Salarii.Teste.MultiSpital.ApiImportTeste.Arhiva_se_verifica_apoi_se_importa_intr_un_spital_gol
- Salarii.Teste.MultiSpital.ApiInchidereTeste.O_lege_noua_a_deducerii_inseamna_doar_un_rand_nou_de_parametri
- Salarii.Teste.SpitalGol.SpitalGolTeste.De_la_spital_nou_la_statul_de_plata

## M05 sindicatul scade din impozit la orice contract (greșeala veche)
Fișier: src/Salarii.Calcul/CalculSalariu.Contributii.cs. Durată 182s. Sumar: ('498', '2', '495', '1')
PRINSĂ de 2 teste:
- Salarii.Teste.Calcul.CalculContributiiTeste.In_afara_functiei_de_baza_cotizatia_de_sindicat_nu_scade_din_impozit
- Salarii.Teste.Golden.D112GoldenTeste.Cifrele_trec_verificarile_ANAF

## M06 prima zi de concediu medical se plătește mereu
Fișier: src/Salarii.Calcul/CalculSalariu.ConcediiMedicale.cs. Durată 171s. Sumar: ('498', '19', '478', '1')
PRINSĂ de 19 teste:
- Salarii.Teste.Calcul.CalculD112Teste.Certificatul_de_boala_cu_prima_zi_neplatita_in_sectiunea_D
- Salarii.Teste.Calcul.CalculD112Teste.Concediile_medicale_ale_lunii_in_C2_pe_randuri
- Salarii.Teste.Calcul.CalculD112Teste.Fisierul_XML_are_toate_sectiunile_si_trece_schema_ANAF
- Salarii.Teste.Calcul.CalculD112Teste.Verificarea_ANAF_in_sectiunea_D
- Salarii.Teste.Calcul.CalculVenitBrutTeste.In_perioada_din_setarile_156_157_prima_zi_a_certificatului_initial_nu_se_plateste
- Salarii.Teste.Golden.ContributiiGoldenTeste.Somaj_CAS_si_CASS_identice_cu_programul_vechi
- Salarii.Teste.Golden.ContributiiGoldenTeste.Venit_net_deducere_si_impozit_identice_cu_programul_vechi
- Salarii.Teste.Golden.D112GoldenTeste.Cifrele_trec_verificarile_ANAF
- Salarii.Teste.Golden.D112GoldenTeste.Partea_angajatorului_ca_in_D112_veche
- Salarii.Teste.Golden.D112GoldenTeste.Sectiunea_B_ca_in_D112_veche
- Salarii.Teste.Golden.D112GoldenTeste.Sectiunea_D_ca_in_D112_veche
- Salarii.Teste.Golden.D112GoldenTeste.Sectiunea_E_ca_in_D112_veche
- Salarii.Teste.Golden.PlataGoldenTeste.Retineri_si_rest_de_plata_identice_cu_programul_vechi
- Salarii.Teste.Golden.VenitBrutGoldenTeste.Concedii_medicale_identice_cu_programul_vechi
- Salarii.Teste.Golden.VenitBrutGoldenTeste.Concedii_medicale_pe_certificat_identice_cu_programul_vechi
- Salarii.Teste.Golden.VenitBrutGoldenTeste.Norma_de_hrana_si_venitul_brut_identice_cu_programul_vechi
- Salarii.Teste.MultiSpital.ApiConcediiMedicaleTeste.Certificatul_si_continuarea_lui_se_platesc_la_calculul_lunii
- Salarii.Teste.MultiSpital.ApiImportTeste.Arhiva_se_verifica_apoi_se_importa_intr_un_spital_gol
- Salarii.Teste.SpitalGol.SpitalGolTeste.De_la_spital_nou_la_statul_de_plata

## M07 suma netaxabilă la salariul minim rămâne în baza CAM
Fișier: src/Salarii.Calcul/CalculSalariu.Contributii.cs. Durată 173s. Sumar: ('498', '1', '496', '1')
PRINSĂ de 1 teste:
- Salarii.Teste.SpitalGol.SpitalGolTeste.De_la_spital_nou_la_statul_de_plata

## M08 boala profesională (04) are din nou CAS
Fișier: src/Salarii.Calcul/CalculSalariu.Contributii.cs. Durată 177s. Sumar: ('498', '0', '497', '1')
NEPRINSĂ: toate testele trec cu regula stricată.

## M09 indemnizația de maternitate (08) se impozitează
Fișier: src/Salarii.Calcul/CalculSalariu.Contributii.cs. Durată 178s. Sumar: ('498', '0', '497', '1')
NEPRINSĂ: toate testele trec cu regula stricată.

## M10 deducere personală și la contractul secundar
NU SE CONSTRUIEȘTE:
C:\Users\andre\AppData\Local\Temp\claude\s\531371372445\scratchpad\mut\src\Salarii.Calcul\CalculSalariu.Contributii.cs(401,30): error CS0841: Cannot use local variable 'sm' before it is declared [C:\Users\andre\AppData\Local\Temp\claude\s\531371372445\scratchpad\mut\src\Salarii.Calcul\Salarii.Calcul.csproj]

Build FAILED.

C:\Users\andre\AppData\Local\Temp\claude\s\531371372445\scratchpad\mut\src\Salarii.Calcul\CalculSalariu.Contributii.cs(401,30): error CS0841: Cannot use local variable 'sm' before it is declared [C:\Users\andre\AppData\Local\Temp\claude\s\531371372445\scratchpad\mut\src\Salarii.Calcul\Salarii.Calcul.csproj]
    0 Warning(s)
    1 Error(s)

Time Elapsed 00:00:01.03


## M11 baza minimă de CAS/CASS nu mai scade cu suma netaxabilă
Fișier: src/Salarii.Calcul/CalculSalariu.Contributii.cs. Durată 180s. Sumar: ('498', '3', '494', '1')
PRINSĂ de 3 teste:
- Salarii.Teste.Calcul.CalculContributiiTeste.Baza_minima_scade_cu_suma_netaxabila_si_pentru_cine_nu_primeste_suma
- Salarii.Teste.Calcul.CalculContributiiTeste.In_septembrie_2026_salariul_minim_cu_norma_intreaga_are_200_lei_netaxabili
- Salarii.Teste.Golden.D112GoldenTeste.Partea_angajatorului_ca_in_D112_veche

## M12 vechimea: anul are 13 luni
Fișier: src/Salarii.Calcul/VechimeLunara.cs. Durată 178s. Sumar: ('498', '3', '494', '1')
PRINSĂ de 3 teste:
- Salarii.Teste.Calcul.VechimeLunaraTeste.Luna_a_douasprezecea_trece_in_ani
- Salarii.Teste.Golden.VechimeGoldenTeste.Vechimea_dupa_inchiderea_lui_august_e_cea_din_septembrie
- Salarii.Teste.MultiSpital.ApiInchidereTeste.Inchiderea_actualizeaza_vechimea_si_deschide_luna_urmatoare

## M13 orele de noapte plătite la jumătate din procent
Fișier: src/Salarii.Calcul/CalculSalariu.OreSiConcedii.cs. Durată 174s. Sumar: ('498', '1', '496', '1')
PRINSĂ de 1 teste:
- Salarii.Teste.Calcul.CalculSporuriSiOreTeste.Ore_de_noapte_suplimentare_si_duble

## M14 fără salariu net, reținerile se rețin totuși
Fișier: src/Salarii.Calcul/CalculSalariu.Plata.cs. Durată 179s. Sumar: ('498', '1', '496', '1')
PRINSĂ de 1 teste:
- Salarii.Teste.Calcul.CalculPlataTeste.Fara_salariu_net_nu_se_retine_nimic

## M15 CAM-ul din D112 trunchiat în loc de rotunjit
Fișier: src/Salarii.Calcul/D112/CalculD112.Angajator.cs. Durată 178s. Sumar: ('498', '7', '490', '1')
PRINSĂ de 7 teste:
- Salarii.Teste.Calcul.CalculD112Teste.Accidentul_de_munca_in_C3_si_in_fondul_de_salarii
- Salarii.Teste.Calcul.CalculD112Teste.Concediile_medicale_ale_lunii_in_C2_pe_randuri
- Salarii.Teste.Calcul.CalculD112Teste.Obligatiile_de_plata_ale_spitalului_sunt_totalurile_asiguratilor
- Salarii.Teste.Calcul.CalculD112Teste.Problemele_D112_ale_lunii_au_marca_si_tipul_lor
- Salarii.Teste.MultiSpital.ApiInchidereTeste.Inchiderea_actualizeaza_vechimea_si_deschide_luna_urmatoare
- Salarii.Teste.MultiSpital.ApiInchidereTeste.O_lege_noua_a_deducerii_inseamna_doar_un_rand_nou_de_parametri
- Salarii.Teste.SpitalGol.SpitalGolTeste.De_la_spital_nou_la_statul_de_plata

## M16 cumul: al treilea contract nu mai vede primul (sumele pe CNP se înlocuiesc, nu se adună)
Fișier: src/Salarii.Calcul/CalculLuna.cs. Durată 179s. Sumar: ('498', '0', '497', '1')
NEPRINSĂ: toate testele trec cu regula stricată.

## M17 impozit 16% în grila șablonului
Fișier: src/Salarii.Date/Sabloane/sablon-national.json. Durată 173s. Sumar: ('498', '4', '493', '1')
PRINSĂ de 4 teste:
- Salarii.Teste.Date.SablonNationalTeste.Un_spital_configurat_doar_din_sablon_are_parametrii_lunii
- Salarii.Teste.Date.SablonNationalTeste.Valorile_legale_sunt_cele_din_programul_vechi
- Salarii.Teste.MultiSpital.ApiSetariTeste.Consultarea_citeste_setarile_si_parametrii_dar_nu_le_schimba
- Salarii.Teste.SpitalGol.SpitalGolTeste.De_la_spital_nou_la_statul_de_plata

## M18 concediul de odihnă nu mai scade zilele lucrate
Fișier: src/Salarii.Calcul/CalculSalariu.cs. Durată 174s. Sumar: ('498', '21', '476', '1')
PRINSĂ de 21 teste:
- Salarii.Teste.Calcul.CalculSalariuBazaTeste.Concediul_fara_data_de_sfarsit_o_primeste_din_numarul_de_zile_lucratoare
- Salarii.Teste.Calcul.CalculSalariuBazaTeste.Concediul_scade_zilele_lucrate_si_salariul_de_baza
- Salarii.Teste.Calcul.CalculSporuriSiOreTeste.Spor_CFP_tip_12_se_calculeaza_separat_si_intra_in_concediu
- Salarii.Teste.Calcul.CalculSporuriSiOreTeste.Spor_suma_fixa_peste_50_se_plateste_si_in_concediul_de_odihna
- Salarii.Teste.Calcul.CalculSporuriSiOreTeste.Sporul_suplimentar_si_partea_lui_din_concediu
- Salarii.Teste.Calcul.CalculVenitBrutTeste.Norma_de_hrana_se_da_proportional_cu_zilele_lucrate
- Salarii.Teste.Calcul.CalculVenitBrutTeste.OUG_63_asistentii_primesc_500_proportional_cu_zilele_lucrate_si_concediul_de_odihna
- Salarii.Teste.Golden.ContributiiGoldenTeste.Somaj_CAS_si_CASS_identice_cu_programul_vechi
- Salarii.Teste.Golden.ContributiiGoldenTeste.Venit_net_deducere_si_impozit_identice_cu_programul_vechi
- Salarii.Teste.Golden.D112GoldenTeste.Asiguratii_si_sectiunea_A_ca_in_D112_veche
- Salarii.Teste.Golden.D112GoldenTeste.Cifrele_trec_verificarile_ANAF
- Salarii.Teste.Golden.D112GoldenTeste.Partea_angajatorului_ca_in_D112_veche
- Salarii.Teste.Golden.D112GoldenTeste.Sectiunea_B_ca_in_D112_veche
- Salarii.Teste.Golden.D112GoldenTeste.Sectiunea_E_ca_in_D112_veche
- Salarii.Teste.Golden.PlataGoldenTeste.Retineri_si_rest_de_plata_identice_cu_programul_vechi
- Salarii.Teste.Golden.PlataGoldenTeste.Retinerile_pe_rand_identice_cu_programul_vechi
- Salarii.Teste.Golden.SalariuBazaGoldenTeste.Salariu_de_baza_si_spor_de_vechime_identice_cu_programul_vechi
- Salarii.Teste.Golden.VenitBrutGoldenTeste.Garzi_si_OUG_63_identice_cu_programul_vechi
- Salarii.Teste.Golden.VenitBrutGoldenTeste.Norma_de_hrana_si_venitul_brut_identice_cu_programul_vechi
- Salarii.Teste.MultiSpital.ApiImportTeste.Arhiva_se_verifica_apoi_se_importa_intr_un_spital_gol
- Salarii.Teste.SpitalGol.SpitalGolTeste.De_la_spital_nou_la_statul_de_plata
