import { useQuery } from '@tanstack/react-query'
import { api } from './api'
import { normalizeaza } from './format'
import type { ContCuParola } from './utilizatori'

// Modulul de administrare (super-admin): spitalele și punerea lor în funcțiune
// (src/Salarii.Catalog/ServiciuAdministrare.cs, /api/admin/...).

export interface StareSpital {
  cod: string
  nume: string
  cui: string
  adresa: string
  activ: boolean
  dataCreare: string
  dataDezactivare: string | null
  /** Are parametrii legali și nomenclatoarele (din șablon sau din import). */
  configurat: boolean
  /** Persoanele cu contract neîncetat în luna de lucru. */
  angajati: number
  lunaDeLucru: string | null
  ultimaLunaInchisa: string | null
  conturi: number
  /** Baza spitalului nu se poate citi (mesajul pentru super-admin). */
  problemaBaza: string | null
  /** Ultimul export complet al datelor. */
  dataExport: string | null
  /** Datele au fost șterse definitiv. */
  dataStergere: string | null
  /** Cheia CNP lipsește sau nu deschide CNP-urile din baza spitalului (mesajul pentru super-admin). */
  problemaCheie: string | null
  /** De la ce dată se pot șterge datele (după dezactivare și export); null = încă nu. */
  stergereDe: string | null
  /** Datele se pot șterge acum. */
  poateFiSters: boolean
}

export interface SpitalPusInFunctiune {
  spital: StareSpital
  administrator: ContCuParola
}

export function useSpitale() {
  return useQuery({ queryKey: ['admin-spitale'], queryFn: () => api.get<StareSpital[]>('/api/admin/spitale') })
}

export function useSpital(cod: string) {
  return useQuery({ queryKey: ['admin-spitale', cod], queryFn: () => api.get<StareSpital>(`/api/admin/spitale/${cod}`) })
}

/** Starea pe scurt, pentru listă și fișă. */
export function textStareSpital(s: StareSpital): string {
  if (s.dataStergere) return 'Date șterse'
  if (!s.activ) return 'Dezactivat'
  if (s.problemaBaza) return 'Baza nu se poate citi'
  if (s.problemaCheie) return 'Cheia CNP nu e în ordine'
  if (!s.configurat) return 'Neconfigurat: așteaptă importul sau șablonul'
  if (!s.lunaDeLucru) return 'Configurat, luna de lucru nepornită'
  return 'În lucru'
}

const cuvinteMici = new Set(['de', 'si', 'din', 'al', 'a', 'la', 'cu', 'pentru'])

/**
 * Codul propus din numele spitalului: inițialele cuvintelor și ultimul cuvânt întreg, fără diacritice
 * („Spitalul Municipal de Test” → „sm_test”). Se poate schimba înainte de salvare; după, nu se mai schimbă.
 */
export function codDinNume(nume: string): string {
  const cuvinte = normalizeaza(nume).split(/[^a-z0-9]+/).filter((c) => c !== '' && !cuvinteMici.has(c))
  if (cuvinte.length === 0) return ''
  const ultimul = cuvinte[cuvinte.length - 1]
  let cod = cuvinte.length === 1 ? ultimul : `${cuvinte.slice(0, -1).map((c) => c[0]).join('')}_${ultimul}`
  if (!/^[a-z]/.test(cod)) cod = `s${cod}`
  return cod.slice(0, 30).replace(/_+$/, '')
}

export const esteCodValid = (cod: string) => /^[a-z][a-z0-9_]{1,29}$/.test(cod)

/** CUI-ul fără „RO” și spații, ca în D112. */
export const cuiFaraRo = (cui: string) => cui.replace(/\s/g, '').replace(/^ro/i, '')

/** Cifra de control a CUI-ului (cheia 753217532), aceeași regulă ca pe server (`VerificareD112.EsteCuiValid`). */
export function esteCuiValid(text: string): boolean {
  const cui = cuiFaraRo(text)
  if (!/^[1-9]\d{1,9}$/.test(cui)) return false
  const corp = cui.slice(0, -1).padStart(9, '0')
  const cheie = '753217532'
  let suma = 0
  for (let i = 0; i < 9; i++) suma += Number(corp[i]) * Number(cheie[i])
  return ((suma * 10) % 11) % 10 === Number(cui[cui.length - 1])
}

/** Ce ar aduce importul din programul vechi (src/Salarii.Import/ServiciuImportVechi.cs). */
export interface VerificareImport {
  lunaCurenta: string
  numeUnitate: string
  cuiUnitate: string
  angajati: number
  gasite: { ce: string; cate: number }[]
  observatii: string[]
  /** Motivele pentru care importul nu se poate face. */
  opresc: string[]
}

export interface RezultatImport {
  spital: StareSpital
  import: VerificareImport
}

/** O greșeală din fișierul Excel, la foaia, rândul și coloana ei (src/Salarii.Servicii/ImportExcel/CitireExcel.cs). */
export interface ProblemaImportExcel {
  foaie: string
  rand: number | null
  coloana: string | null
  mesaj: string
}

/** Ce a găsit verificarea fișierului Excel (src/Salarii.Import/ServiciuImportExcel.cs). */
export interface VerificareImportExcel {
  luna: string
  angajati: number
  gasite: { ce: string; cate: number }[]
  /** Primele greșeli din fișier (cel mult 300); `totalProbleme` le numără pe toate. */
  probleme: ProblemaImportExcel[]
  totalProbleme: number
  observatii: string[]
  /** Ce oprește importul în afara fișierului (spital neconfigurat, cu angajați, dezactivat). */
  opresc: string[]
}

export interface RezultatImportExcel {
  spital: StareSpital
  import: VerificareImportExcel
}

/** Numele tabelelor importate, pe înțelesul utilizatorului. */
const numeImportate: Record<string, string> = {
  persoane: 'Persoane',
  persoane_intretinere: 'Persoane în întreținere',
  contracte: 'Contracte de muncă',
  salarii_tarifare: 'Salarii tarifare',
  sporuri_acordate: 'Sporuri acordate',
  retineri_contract: 'Rețineri',
  concedii: 'Concedii',
  certificate_medicale: 'Certificate medicale',
  garzi: 'Gărzi',
  ore_speciale: 'Ore speciale',
  prime: 'Prime',
  ajutoare_deces: 'Ajutoare de deces',
  valori_luna: 'Valori ale lunii',
  valori_referinta: 'Valori de referință (pentru concedii)',
  'rezultate_luna (istoric)': 'Rezultate din lunile trecute',
  sume_platite_anterior: 'Sume plătite cu programul vechi (pentru comparare)',
  note_contabile_randuri: 'Rânduri ale notei contabile',
  functii: 'Funcții',
  locuri_munca: 'Locuri de muncă',
  venituri_anterioare: 'Luni de venituri anterioare',
}

export const numeImportat = (ce: string) => numeImportate[ce] ?? ce.replace(/_/g, ' ')
