import { useQuery } from '@tanstack/react-query'
import type { ModCalculRetinere } from './angajati'
import { api } from './api'

// Datele unui angajat într-o lună (src/Salarii.Servicii/DateLuna.cs): pontajul (orele speciale), concediile, gărzile,
// primele și reținerile. Fiecare scriere răspunde cu luna actualizată.

export interface Perioada {
  deLa: string
  panaLa: string
}

export interface OreSpeciale {
  id: number
  deLa: string | null
  panaLa: string | null
  oreNoapte: number
  ore150: number
  ore200: number
  ore300: number
  oreDuble: number
  zileAbsente: number
  zileAbsenteNemotivate: number
  zileNelucrate: number
  orePenalizare: number
  zileRepaos: number
  modificabil: boolean
}

export interface Concediu {
  id: number
  tipConcediuId: number
  tip: string
  deLa: string | null
  panaLa: string | null
  zileLucratoare: number
  dinAnulTrecut: boolean
  marcaInlocuitor: number | null
  modificabil: boolean
}

export type MotivPlataPrimaZi = 'NuEsteCazul' | 'ConcediuExclus' | 'Spitalizare' | 'ProgramNationalSanatate'
export type LocPrescriere = 'Nespecificat' | 'MedicFamilie' | 'Spital' | 'Ambulatoriu' | 'CasaDeAsigurari'

/** Un certificat medical; zilele și sumele pe plătitori se scriu la calculul lunii (0 până atunci). */
export interface ConcediuMedical {
  id: number
  tipConcediuMedicalId: number | null
  tip: string
  codIndemnizatie: string
  seria: string
  numar: string
  dataCertificat: string | null
  deLa: string | null
  panaLa: string | null
  continuare: boolean
  seriaInitial: string
  numarInitial: string
  zileAnterioare: number
  zileCalendaristice: number
  zileLucratoare: number
  bazaCalcul: number
  zileBazaCalcul: number
  /** Baza a fost scrisă de mână (din adeverință): la o corectare formularul pornește cu ea. */
  bazaScrisaDeMana: boolean
  medieZilnica: number
  procent: number
  indemnizatieZilnica: number
  codDiagnostic: string
  codUrgenta: string
  codBoalaContagioasa: string
  cnpCopil: string
  motivPlataPrimaZi: MotivPlataPrimaZi
  locPrescriere: LocPrescriere
  ambulatoriu: boolean
  spitalizare: boolean
  sectieSpital: string
  programNationalSanatate: boolean
  nrAvizMedicExpert: string
  numeMedic: string
  itmDsp: boolean
  urgenta: boolean
  zileUnitate: number
  sumaUnitate: number
  zileBuget: number
  sumaBuget: number
  zileFaambp: number
  sumaFaambp: number
  modificabil: boolean
  /** În continuarea unui certificat care nu e în program (datele celui inițial scrise de mână). */
  continuareDinAfara: boolean
  dataInceputInitial: string | null
  /** Diferența de indemnizație pentru luna anterioară, plătită cu acest certificat (D112: D_20a, D_21a). */
  diferentaUnitate: number
  diferentaAsigurari: number
}

/** Ce rezultă din certificat înainte de salvare (baza, procentul, indemnizația pe zi). */
export interface CalculConcediuMedical {
  continuare: boolean
  seriaInitial: string
  numarInitial: string
  zileAnterioare: number
  zileCalendaristice: number
  zileLucratoare: number
  bazaCalcul: number
  zileBazaCalcul: number
  bazaDinIstoric: boolean
  luniIstoric: number
  luniCerute: number
  medieZilnica: number
  procent: number
  indemnizatieZilnica: number
  observatii: string[]
}

export interface Garda {
  id: number
  tipGardaId: number
  tip: string
  data: string | null
  nrOre: number
  valoareSuplimentara: number
  nrLiniiOug63: number
  modificabil: boolean
}

export interface Retinere {
  id: number
  tipRetinereId: number | null
  tip: string
  modCalcul: ModCalculRetinere
  valoare: number
  deLa: string | null
  panaLa: string | null
  comision: number
  act: string
  destinatar: string
  modificabil: boolean
}

export interface Prima {
  id: number
  tipPrimaId: number | null
  tip: string
  data: string | null
  valoare: number
  modificabil: boolean
}

export interface LunaAngajat {
  marca: number
  nume: string
  luna: string
  modificabila: boolean
  perioadePontaj: Perioada[]
  oreSpeciale: OreSpeciale[]
  concedii: Concediu[]
  concediiMedicale: ConcediuMedical[]
  garzi: Garda[]
  retineri: Retinere[]
  prime: Prima[]
  /** Sumele lunii scrise de mână; null dacă angajatul nu e activ în lună. */
  sume: SumeLuna | null
}

/** Sumele lunii scrise de mână (src/Salarii.Servicii/ServiciuLuna.Sume.cs), în lei întregi. */
export interface SumeLuna {
  premii: number
  diferente: number
  coCompensat: number
  procentSporSuplimentar: number
  sporSuplimentarFix: number
  diferentaCMUnitate: number
  diferentaCMAsigurari: number
  diferenteNet: number
  diferenteBursa: number
  impozitDiferenta: number
  impozitNormaHranaSuplimentar: number
  normaHranaManuala: boolean
  normaHrana: number
  areBursa: boolean
}

/** Luna unui angajat: luna de lucru sau, cu `luna` („2026-08”), o lună trecută (doar de citit dacă e închisă). */
export function useLunaAngajat(marca: number | null, luna?: string | null) {
  return useQuery({
    queryKey: ['luna-angajat', marca, luna ?? null],
    queryFn: () => api.get<LunaAngajat>(`/api/spital/angajati/${marca}/luna${luna ? `?luna=${luna}-01` : ''}`),
    enabled: marca !== null,
  })
}

/** Ce se reîncarcă după o modificare în luna unui angajat (calculul vechi nu mai e la zi). */
export function cheiLuna(marca: number): unknown[][] {
  return [['luna-angajat', marca], ['stat-de-plata'], ['inchidere'], ['verificare-luna']]
}

export const numeModCalculRetinere: Record<ModCalculRetinere, string> = {
  SumaFixa: 'sumă fixă',
  ProcentDinVenitulBrut: 'procent din venitul brut',
  ProcentDinSalariulTarifar: 'procent din salariul de încadrare',
  ProcentDinSalariulZilelorLucrate: 'procent din salariul zilelor lucrate',
  DinProgramulVechi: 'din programul vechi',
}
