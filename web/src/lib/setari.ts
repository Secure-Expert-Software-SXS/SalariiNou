import { formatLei, formatNumar } from '@/lib/format'
import { useQuery } from '@tanstack/react-query'
import { api } from './api'

// Setările spitalului și parametrii legali. Valorile setărilor circulă în formatul fix al serverului: „1”/„0” pentru
// da/nu, numere cu punct, date aaaa-ll-zz, liste de coduri despărțite prin virgulă.

export type TipSetare =
  | 'DaNu'
  | 'Numar'
  | 'Suma'
  | 'Procent'
  | 'Data'
  | 'Formula'
  | 'BazaCalcul'
  | 'TipRetinere'
  | 'TipSpor'
  | 'ListaTipuriGarda'
  | 'Text'
  | 'Email'
  | 'CodCaen'
  | 'CasaSanatate'

export interface PerioadaValoare {
  valabilDeLa: string
  valabilPanaLa: string | null
  valoare: string
}

export interface Setare {
  cod: string
  denumire: string
  tip: TipSetare
  explicatie: string
  valoare: string
  implicita: boolean
  istoric: PerioadaValoare[]
}

export interface ElementCod {
  cod: string
  denumire: string
}

export interface Setari {
  luna: string
  grupe: { titlu: string; setari: Setare[] }[]
  bazeCalcul: ElementCod[]
}

export interface Parametru {
  cod: string
  denumire: string
  unitate: string
  valoare: number | null
  /** Toate perioadele, cea mai nouă prima; adaugatDeSpital: valoarea a pus-o administratorul spitalului. */
  istoric: { valabilDeLa: string; valabilPanaLa: string | null; valoare: number; adaugatDeSpital: boolean }[]
}

/** O valoare legală schimbată la actualizarea centrală, scrisă ca pe ecran („4.325 lei”; „—” = niciuna). */
export interface SchimbareParametru {
  ce: string
  dinLuna: string
  inainte: string
  dupa: string
}

export interface ParametriLegali {
  luna: string
  /** Ultima actualizare centrală care a schimbat ceva în spital. */
  ultimaActualizare: { data: string; utilizator: string; schimbari: SchimbareParametru[] } | null
  grupe: { titlu: string; parametri: Parametru[] }[]
  impozit: { venitDeLa: number; venitPanaLa: number; procent: number }[]
  procenteConcediuMedical: { codIndemnizatie: string; zileDeLa: number; zilePanaLa: number; procent: number }[]
}

export function useSetari() {
  return useQuery({ queryKey: ['setari'], queryFn: () => api.get<Setari>('/api/spital/setari') })
}

export function useParametriLegali() {
  return useQuery({ queryKey: ['parametri-legali'], queryFn: () => api.get<ParametriLegali>('/api/spital/parametri-legali') })
}

/** Valoarea cu unitatea ei: „4.325 lei”, „25%”, „20% din salariul minim”, „26 ani”. */
export function textParametru(n: number, unitate: string) {
  switch (unitate) {
    case 'lei':
      return `${formatLei(n)} lei`
    case '%':
      return `${formatNumar(n)}%`
    case 'da/nu':
      return n ? 'Da' : 'Nu'
    default:
      return unitate.startsWith('%') ? `${formatNumar(n)}${unitate}` : `${formatNumar(n)} ${unitate}`
  }
}
