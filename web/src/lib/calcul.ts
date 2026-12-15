import { useQuery } from '@tanstack/react-query'
import { api } from './api'

// Calculul lunii (src/Salarii.Servicii/ServiciuCalcul.cs și ServiciuInchidere.cs): verificarea dinainte, calculul,
// statul de plată din rezultatele păstrate și ce oprește închiderea.

/** O problemă a lunii; „grava” = angajatul nu se poate calcula până nu se repară datele. */
export interface ProblemaLuna {
  marca: number
  nume: string
  tip: string
  mesaj: string
  grava: boolean
}

export interface VerificareLuna {
  luna: string
  /** Contractele active în lună (cele care se calculează). */
  angajati: number
  problemeGrave: number
  probleme: ProblemaLuna[]
}

export interface RezultatCalculLuna {
  luna: string
  dataCalcul: string
  calculati: number
  necalculati: number
  totalVenitBrut: number
  totalDePlata: number
  probleme: ProblemaLuna[]
}

/** Un rând al statului de plată (un contract); coloanele de la salariul de bază la alte venituri dau venitul brut. */
export interface RandStat {
  marca: number
  nume: string
  functie: string
  salariuTarifar: number
  zileLucrate: number
  salariuBaza: number
  sporVechime: number
  sporuri: number
  oreSuplimentare: number
  garzi: number
  indemnizatieConcediu: number
  concediiMedicale: number
  prime: number
  alteVenituri: number
  venitBrut: number
  cas: number
  cass: number
  deducerePersonala: number
  impozit: number
  retineri: number
  dePlata: number
  card: number
  restPlata: number
  /** Venitul brut minus CAS și CASS, înainte de impozit. */
  venitNet: number
  bazaImpozit: number
  avans: number
  popriri: number
  sindicat: number
  alteRetineri: number
  /** Ce se adaugă la plată fără să fie în brut (diferențe de net, hrana în afara brutului): închide rândul. */
  sumeAdaugate: number
}

export interface GrupaStat {
  locMunca: string
  randuri: RandStat[]
  total: RandStat
}

export interface StatDePlata {
  luna: string
  /** Gol = luna nu a fost calculată. */
  dataCalcul: string | null
  grupe: GrupaStat[]
  total: RandStat
  probleme: ProblemaLuna[]
  /** Ce cuprinde statul: null = tot spitalul. */
  filtru: string | null
  /** Locurile de muncă și sursele de finanțare ale lunii, pentru alegere. */
  locuri: string[]
  surse: string[]
}

export interface VerificareInchidere {
  luna: string
  lunaUrmatoare: string
  angajati: number
  /** Ce trebuie rezolvat înainte de închidere; o lună cu probleme nu se închide. */
  probleme: string[]
  sePoateInchide: boolean
}

export interface RezultatInchidere {
  lunaInchisa: string
  lunaNoua: string
  /** Contractele cărora li s-a actualizat vechimea. */
  contracte: number
}

/** Ce verifică serverul înainte de calcul; se reface la fiecare deschidere a ecranului (datele se schimbă des). */
export function useVerificareLuna(activ = true) {
  return useQuery({
    queryKey: ['verificare-luna'],
    queryFn: () => api.get<VerificareLuna>('/api/spital/luna/verificare'),
    enabled: activ,
  })
}

/** Statul de plată al unei luni (prima zi a ei), din rezultatele păstrate la calcul. */
/** Partea de adresă cu locul de muncă și sursa de finanțare alese (goale = tot spitalul). */
export function filtruStat(loc = '', sursa = '') {
  return (loc ? `&loc=${encodeURIComponent(loc)}` : '') + (sursa ? `&sursa=${encodeURIComponent(sursa)}` : '')
}

export function useStatDePlata(luna: string | undefined, loc = '', sursa = '') {
  return useQuery({
    queryKey: ['stat-de-plata', luna, loc, sursa],
    queryFn: () => api.get<StatDePlata>(`/api/spital/luna/stat-de-plata?luna=${luna}${filtruStat(loc, sursa)}`),
    enabled: !!luna,
  })
}

export function useVerificareInchidere(activ = true) {
  return useQuery({
    queryKey: ['inchidere'],
    queryFn: () => api.get<VerificareInchidere>('/api/spital/luna/inchidere'),
    enabled: activ,
  })
}

/** Mesajul de închidere care spune că datele s-au schimbat după ultimul calcul (dacă există). */
export function schimbatDupaCalcul(v: VerificareInchidere | undefined): string | undefined {
  return v?.probleme.find((p) => p.startsWith('Datele s-au schimbat'))
}

/** Ce se reîncarcă după un calcul al lunii. */
export const cheiCalcul: unknown[][] = [['stat-de-plata'], ['inchidere'], ['verificare-luna'], ['luna-angajat']]
