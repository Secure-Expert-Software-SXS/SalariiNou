import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { api } from './api'

// Listele lunare (src/Salarii.Servicii/Documente/ListeLunare.cs, ServiciuDocumente.Liste.cs): același model pentru toate,
// cu coloane, grupe și totaluri.

export type TipColoana = 'Text' | 'Lei' | 'Numar' | 'Cod'

export interface ColoanaLista {
  titlu: string
  tip: TipColoana
  /** Lățimea în PDF, în milimetri (coloanele înguste, ca zilele foii de prezență, se strâng și pe ecran). */
  latime: number
  /** Coloana e umbrită (zilele libere din foaia de prezență). */
  umbrita: boolean
}

export interface RandLista {
  /** O valoare pe coloană: text, număr sau null (gol). */
  valori: (string | number | null)[]
}

export interface GrupaLista {
  /** Gol = rândurile nu au grupă. */
  titlu: string
  randuri: RandLista[]
  total: RandLista | null
}

export interface ListaLunara {
  cod: string
  titlu: string
  luna: string
  dataCalcul: string | null
  filtru: string
  coloane: ColoanaLista[]
  grupe: GrupaLista[]
  totalGeneral: RandLista | null
}

export interface TipLista {
  cod: string
  denumire: string
  descriere: string
  /** Are și forma centralizată (doar totalurile pe feluri). */
  centralizat: boolean
  /** Vine din sumele calculate ale lunii (altfel din datele angajaților, pentru orice lună). */
  dinCalcul: boolean
}

export interface RaspunsLista {
  lista: ListaLunara
  /** Lunile care se pot alege, de la cea mai nouă: cele calculate (listele din sume) sau toate (listele de personal). */
  luni: string[]
  locuriMunca: string[]
  surseFinantare: string[]
}

export interface AlegereLista {
  cod: string
  /** Prima zi a lunii; fără ea, cea mai nouă lună calculată. */
  luna?: string
  loc?: string
  sursa?: string
  centralizat?: boolean
}

/** Parametrii cererii (aceiași pentru ecran, PDF și Excel). */
export function parametriLista(a: AlegereLista): string {
  const p = new URLSearchParams()
  if (a.luna) p.set('luna', a.luna)
  if (a.loc) p.set('loc', a.loc)
  if (a.sursa) p.set('sursa', a.sursa)
  if (a.centralizat) p.set('centralizat', 'true')
  const s = p.toString()
  return s ? `?${s}` : ''
}

export function useTipuriListe() {
  return useQuery({ queryKey: ['liste'], queryFn: () => api.get<TipLista[]>('/api/spital/liste'), staleTime: Infinity })
}

export function useLista(a: AlegereLista) {
  return useQuery({
    queryKey: ['lista', a.cod, a.luna ?? '', a.loc ?? '', a.sursa ?? '', !!a.centralizat],
    queryFn: () => api.get<RaspunsLista>(`/api/spital/luna/liste/${a.cod}${parametriLista(a)}`),
    placeholderData: keepPreviousData,
    enabled: a.cod !== '',
  })
}
