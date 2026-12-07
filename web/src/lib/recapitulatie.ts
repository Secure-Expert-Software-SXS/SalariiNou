import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { api } from './api'

// Recapitulația unei luni calculate (src/Salarii.Servicii/Documente/Recapitulatie.cs, ServiciuDocumente).

export interface RandRecapitulatie {
  /** Numărul rândului principal; gol la rândurile „din care” și la titlurile capitolelor. */
  nr: string
  explicatie: string
  /** Lipsește la titlurile capitolelor. */
  suma: number | null
  /** Rând „din care” sau doar informativ. */
  detaliu: boolean
  total: boolean
  /** Un număr de persoane, nu lei. */
  numar: boolean
}

export interface RecapitulatieLuna {
  luna: string
  dataCalcul: string
  /** „Tot spitalul” sau ce s-a ales. */
  filtru: string
  randuri: RandRecapitulatie[]
}

export interface RaspunsRecapitulatie {
  recapitulatie: RecapitulatieLuna
  /** Lunile calculate în acest program, de la cea mai nouă. */
  luniCalculate: string[]
  locuriMunca: string[]
  surseFinantare: string[]
}

export interface AlegereRecapitulatie {
  /** Prima zi a lunii; fără ea, cea mai nouă lună calculată. */
  luna?: string
  loc?: string
  sursa?: string
}

/** Parametrii cererii (aceiași pentru ecran, PDF și Excel). */
export function parametriRecapitulatie(a: AlegereRecapitulatie): string {
  const p = new URLSearchParams()
  if (a.luna) p.set('luna', a.luna)
  if (a.loc) p.set('loc', a.loc)
  if (a.sursa) p.set('sursa', a.sursa)
  const s = p.toString()
  return s ? `?${s}` : ''
}

/** Recapitulația se reface din calculul lunii (ca D112), deci poate dura câteva secunde. */
export function useRecapitulatie(a: AlegereRecapitulatie) {
  return useQuery({
    queryKey: ['recapitulatie', a.luna ?? '', a.loc ?? '', a.sursa ?? ''],
    queryFn: () => api.get<RaspunsRecapitulatie>(`/api/spital/luna/recapitulatie${parametriRecapitulatie(a)}`),
    // La schimbarea lunii sau a locului de muncă, tabelul vechi rămâne până vine cel nou.
    placeholderData: keepPreviousData,
  })
}
