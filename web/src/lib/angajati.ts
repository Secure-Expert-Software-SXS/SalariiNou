import { useQuery } from '@tanstack/react-query'
import { api } from './api'

// Ce trimite API-ul pentru angajați (src/Salarii.Servicii/DatePersonal.cs) și denumirile în română ale alegerilor.

export type FelContract = 'ContractDeMunca' | 'TimpPartial' | 'Garzi'
export type RudaIntretinere = 'Copil' | 'SotSotie' | 'Parinte' | 'Alta'
export type CategorieOug63 =
  | 'Niciuna'
  | 'MediciPrimariSpecialisti'
  | 'MediciRezidenti'
  | 'BiologiChimistiBiochimisti'
  | 'AsistentiTehnicieni'
  | 'AltPersonalMedical'

export const numeFelContract: Record<FelContract, string> = {
  ContractDeMunca: 'Contract de muncă',
  TimpPartial: 'Timp parțial',
  Garzi: 'Doar gărzi',
}

export const numeRuda: Record<RudaIntretinere, string> = {
  Copil: 'Copil',
  SotSotie: 'Soț / soție',
  Parinte: 'Părinte',
  Alta: 'Altă rudă',
}

export const numeCategorieOug63: Record<CategorieOug63, string> = {
  Niciuna: 'Niciuna',
  MediciPrimariSpecialisti: 'Medici primari și specialiști',
  MediciRezidenti: 'Medici rezidenți',
  BiologiChimistiBiochimisti: 'Biologi, chimiști, biochimiști',
  AsistentiTehnicieni: 'Asistenți și tehnicieni',
  AltPersonalMedical: 'Alt personal medical',
}

export interface AngajatInLista {
  marca: number
  nume: string
  prenume: string
  functie: string
  locMunca: string
  fel: FelContract
  dataAngajare: string | null
  dataIncetare: string | null
}

export interface PersoanaIntretinere {
  id: number
  nume: string
  prenume: string
  cnp: string
  ruda: RudaIntretinere
  inIntretinere: boolean
  laScoala: boolean
}

export interface Persoana {
  id: number
  /** Versiunea datelor, trimisă înapoi la modificare: dacă între timp le-a schimbat altcineva, serverul refuză salvarea. */
  versiune: number
  cnp: string
  nume: string
  prenume: string
  sex: string
  dataNasterii: string | null
  numeAnterior: string
  initiala: string
  serieActIdentitate: string
  actEliberatDe: string
  dataActIdentitate: string | null
  strada: string
  numar: string
  bloc: string
  scara: string
  etaj: string
  apartament: string
  localitate: string
  judet: string
  telefon: string
  pensionar: boolean
  /** Pensia e pentru limită de vârstă: la timp parțial e scutit de baza minimă de CAS și CASS. */
  pensieLimitaVarsta: boolean
  elevStudent: boolean
  gradHandicapId: number | null
  persoaneIntretinere: PersoanaIntretinere[]
}

export interface Contract {
  /** Versiunea datelor, trimisă înapoi la modificare: dacă între timp le-a schimbat altcineva, serverul refuză salvarea. */
  versiune: number
  nrContract: number
  fel: FelContract
  locDeMuncaPrincipal: boolean
  temporar: boolean
  dataAngajare: string | null
  dataIncetare: string | null
  sursaFinantare: string
  casaAsigurari: string
  bancaId: number | null
  banca: string
  contBancar: string
  sindicatId: number | null
  faraImpozit: boolean
  faraBonuri: boolean
}

export interface Incadrare {
  id: number
  deLa: string
  panaLa: string | null
  functieId: number | null
  functie: string
  locMuncaId: number | null
  regimLucruId: number | null
  orePeZi: number
  categorieOug63: CategorieOug63 | null
  specialitate: string
  grad: string
  gradatieId: number
  gradId: number
  conditiiMunca: number
  /** Salariul tarifar din martie 2018 (baza gărzilor și a orelor); 0 = necompletat. */
  salariuMartie2018: number
}

export interface Salariu {
  id: number
  deLa: string | null
  panaLa: string | null
  valoare: number
}

export interface SporAcordat {
  id: number
  sporId: number
  spor: string
  valoare: number
  deLa: string | null
  panaLa: string | null
}

export interface Vechime {
  ani: number
  luni: number
  zile: number
  laData: string | null
}

export interface AltContract {
  marca: number
  fel: FelContract
  dataAngajare: string | null
  dataIncetare: string | null
}

export interface FisaAngajat {
  marca: number
  persoana: Persoana
  contract: Contract
  vechime: Vechime
  incadrari: Incadrare[]
  salarii: Salariu[]
  sporuri: SporAcordat[]
  alteContracte: AltContract[]
}

export interface Element {
  id: number
  denumire: string
}

export interface Functie {
  id: number
  denumire: string
  conducere: boolean
  studiiSuperioare: boolean
  categorieOug63: CategorieOug63
  /** Funcție din învățământul medical universitar. */
  umf: boolean
  /**
   * Salariul funcției la normă întreagă, în lei: la execuție pe gradații (0 = bază, 1–5), la conducere pe grade
   * (1 = gradul I, 2 = gradul II); 0 = nestabilit.
   */
  salariiPeGradatii: number[]
}

/** Etichetele salariilor unei funcții, cu poziția lor în `salariiPeGradatii`. */
export function trepteSalariu(conducere: boolean): [number, string][] {
  return conducere
    ? [[1, 'Gradul I'], [2, 'Gradul II']]
    : [[0, 'Bază'], [1, 'Gradația 1'], [2, 'Gradația 2'], [3, 'Gradația 3'], [4, 'Gradația 4'], [5, 'Gradația 5']]
}

export interface LocMunca {
  id: number
  denumire: string
  /** Ordinea în statul de plată (text, ex. „01”). */
  ordine: string
}

/** Cotizația se calculează după formulă (ex. „VenitBrut1 * 1 / 100”), cel mult plafonul (0 = fără plafon). */
export interface Sindicat {
  id: number
  denumire: string
  formula: string
  plafon: number
}

export type FormatFisierBanca = 'ListaExcel' | 'Bcr'
export type CampListaBanca = 'Iban' | 'Nume' | 'Prenume' | 'NumeComplet' | 'Cnp' | 'Suma' | 'Marca' | 'NrCrt'

export const numeFormatFisierBanca: Record<FormatFisierBanca, string> = {
  ListaExcel: 'Listă Excel',
  Bcr: 'Fișierul de salarii BCR',
}

export const numeCampListaBanca: Record<CampListaBanca, string> = {
  Iban: 'Contul (IBAN sau card)',
  Nume: 'Numele',
  Prenume: 'Prenumele',
  NumeComplet: 'Numele și prenumele',
  Cnp: 'CNP',
  Suma: 'Suma',
  Marca: 'Marca',
  NrCrt: 'Numărul curent',
}

/** O coloană a listei Excel pentru bancă: titlul din capul tabelului și ce conține. */
export interface ColoanaListaBanca {
  titlu: string
  camp: CampListaBanca
}

export interface Banca {
  id: number
  nume: string
  card: boolean
  /** Codul băncii din IBAN (caracterele 5–8, ex. RNCB la BCR). */
  codIban: string
  formatFisier: FormatFisierBanca
  /** Contul spitalului la această bancă (cerut de fișierul BCR). */
  contPlatitor: string
  conventie: string
  /** Valuta contului în fișierul BCR; goală = ROL, ca în exemplul BCR. */
  valutaCont: string
  coloaneLista: ColoanaListaBanca[]
}

export type FelSpor = 'Obisnuit' | 'IndemnizatieConducere' | 'SalariuMerit' | 'ControlFinanciarPreventiv' | 'Doctorat' | 'DinProgramulVechi'

export type ModCalculSpor = 'SumaFixa' | 'ProcentDinSalariu' | 'DinProgramulVechi'

export interface Spor {
  id: number
  denumire: string
  denumireScurta: string
  fel: FelSpor
  modCalcul: ModCalculSpor
  procent: number
  valoareImplicita: number
  sePlatesteSiInConcediu: boolean
  intraInSalariulDeBaza: boolean
  /** Temeiul legal, pentru transparența veniturilor salariale (gol = necompletat). */
  temeiLegal: string
}

export type ModCalculRetinere =
  | 'SumaFixa'
  | 'ProcentDinVenitulBrut'
  | 'ProcentDinSalariulTarifar'
  | 'ProcentDinSalariulZilelorLucrate'
  | 'DinProgramulVechi'

export interface TipRetinere {
  id: number
  denumire: string
  modCalcul: ModCalculRetinere
  procent: number
  categorie: 'Alta' | 'Poprire' | 'Chirie' | 'ComisionCec'
  esteAvans: boolean
  esteAvansConcediu: boolean
}

/** Categoria spune ce mai cere certificatul („IngrijireCopilBolnav” → CNP-ul copilului, „…_Urgenta” → codul de urgență). */
export interface TipConcediuMedical {
  id: number
  denumire: string
  categorie: string
  /** Tip exceptat de lege de la neplata primei zile (ex. 07, 08, 15). */
  scutitNeplataPrimaZi: boolean
}

export interface TipPrima {
  id: number
  denumire: string
  sumaBruta: boolean
}

export interface Nomenclatoare {
  functii: Functie[]
  banci: Banca[]
  sporuri: Spor[]
  locuriMunca: LocMunca[]
  regimuriLucru: Element[]
  sindicate: Sindicat[]
  gradeHandicap: Element[]
  gradatii: Element[]
  grade: Element[]
  tipuriConcediu: Element[]
  tipuriConcediuMedical: TipConcediuMedical[]
  tipuriGarda: Element[]
  tipuriPrima: TipPrima[]
  tipuriRetinere: TipRetinere[]
  /** Listele oficiale ale D112: casele de sănătate și condițiile de muncă (0 = normale). */
  caseSanatate: { cod: string; denumire: string }[]
  conditiiMunca: { cod: number; denumire: string; categorie: 'Normale' | 'Deosebite' | 'Speciale' }[]
}

export function useAngajati(toti: boolean) {
  return useQuery({
    queryKey: ['angajati', toti],
    queryFn: () => api.get<AngajatInLista[]>(`/api/spital/angajati?activi=${!toti}`),
  })
}

export function useFisa(marca: number) {
  return useQuery({
    queryKey: ['angajat', marca],
    queryFn: () => api.get<FisaAngajat>(`/api/spital/angajati/${marca}`),
  })
}

export function useNomenclatoare() {
  return useQuery({
    queryKey: ['nomenclatoare'],
    queryFn: () => api.get<Nomenclatoare>('/api/spital/nomenclatoare'),
    staleTime: 5 * 60_000,
  })
}

export interface StareLuni {
  lunaDeLucru: string
  pornita: boolean
  ultimaLunaInchisa: string | null
  /** Spitalul nu are încă nicio lună: prima se pornește de mână; următoarele se deschid la închidere. */
  poatePorniPrimaLuna: boolean
}

/** Luna de lucru a spitalului (prima zi a ei), de la care se pot face modificări. */
export function useLuna() {
  return useQuery({ queryKey: ['luna'], queryFn: () => api.get<StareLuni>('/api/spital/luna') })
}

/** Ce se reîncarcă după o modificare a unui angajat. */
export function cheiAngajat(marca: number): unknown[][] {
  return [['angajat', marca], ['angajati'], ['stat-de-plata'], ['inchidere'], ['verificare-luna'], ['rezumat']]
}

/** Denumirea unui element din nomenclator, după id (gol dacă lipsește). */
export function denumire(lista: Element[] | undefined, id: number | null | undefined): string {
  return lista?.find((e) => e.id === id)?.denumire.trim() ?? ''
}
