import { useQuery } from '@tanstack/react-query'
import { api, descarca } from './api'
import type { FormatFisierBanca } from './angajati'
import type { ProblemaLuna } from './calcul'

// Plata salariilor pe card (src/Salarii.Servicii/ServiciuPlataCard.cs): pe bănci, cu fișierul fiecărei bănci.

export interface BancaPlata {
  bancaId: number
  banca: string
  format: FormatFisierBanca
  persoane: number
  total: number
  /** Ce oprește fișierul acestei bănci (ex. lipsește contul spitalului la BCR). */
  probleme: string[]
  sePoateDescarca: boolean
}

export interface PlataCard {
  /** Prima zi a lunii; lipsește când nicio lună nu e calculată. */
  luna: string | null
  luniCalculate: string[]
  dataCalcul: string | null
  /** Suma pe card din statul de plată (toți angajații). */
  totalCard: number
  banci: BancaPlata[]
  /** Persoanele care nu intră în niciun fișier. */
  probleme: ProblemaLuna[]
  /** Datele lunii de lucru s-au schimbat după calcul. */
  avertisment: string | null
  detaliiImplicite: string
  /** Sursele de finanțare ale celor plătiți pe card în lună („Fără sursă” la cei fără). */
  surse: string[]
  /** Sursa aleasă; null = toate. */
  sursa: string | null
}

export function usePlataCard(luna: string | undefined, sursa: string | undefined) {
  const q = new URLSearchParams()
  if (luna) q.set('luna', luna)
  if (sursa) q.set('sursa', sursa)
  const s = q.toString()
  return useQuery({
    queryKey: ['plata-card', luna ?? '', sursa ?? ''],
    queryFn: () => api.get<PlataCard>(`/api/spital/plata-card${s ? `?${s}` : ''}`),
  })
}

/** Partea de adresă cu sursa aleasă, pentru fișierele unei bănci. */
export const cuSursa = (sursa: string | null) => (sursa ? `&sursa=${encodeURIComponent(sursa)}` : '')

/** Fișierul pentru bancă (lista Excel sau fișierul BCR). */
export const descarcaFisierBanca = (cale: string) =>
  descarca(cale, 'Contul dumneavoastră nu are dreptul să descarce fișierele pentru bancă.')
