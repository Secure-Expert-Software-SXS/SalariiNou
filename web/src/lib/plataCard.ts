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
}

export function usePlataCard(luna: string | undefined) {
  return useQuery({
    queryKey: ['plata-card', luna ?? ''],
    queryFn: () => api.get<PlataCard>(`/api/spital/plata-card${luna ? `?luna=${luna}` : ''}`),
  })
}

/** Fișierul pentru bancă (lista Excel sau fișierul BCR). */
export const descarcaFisierBanca = (cale: string) =>
  descarca(cale, 'Contul dumneavoastră nu are dreptul să descarce fișierele pentru bancă.')
