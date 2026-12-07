import { useQuery } from '@tanstack/react-query'
import { api, EroareApi } from './api'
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

/**
 * Descarcă un fișier de la server (cu cookie-ul sesiunii). Greșelile vin ca mesaje, ca la celelalte cereri: o dată
 * a plății în trecut, un text cu semne nepermise.
 */
export async function descarca(cale: string): Promise<void> {
  const r = await fetch(cale, { credentials: 'same-origin' })
  if (!r.ok) {
    let mesaj = 'Fișierul nu s-a putut face. Încercați din nou.'
    let campuri: Record<string, string[]> = {}
    try {
      const p = (await r.json()) as { title?: string; detail?: string; errors?: Record<string, string[]> }
      campuri = p.errors ?? {}
      mesaj = p.errors ? Object.values(p.errors).flat().join(' ') : (p.detail ?? p.title ?? mesaj)
    } catch {
      // fără detalii
    }
    if (r.status === 403) mesaj = 'Contul dumneavoastră nu are dreptul să descarce fișierele pentru bancă.'
    throw new EroareApi(r.status, mesaj, campuri)
  }
  const nume = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(r.headers.get('Content-Disposition') ?? '')?.[1] ?? 'fisier'
  const url = URL.createObjectURL(await r.blob())
  const a = document.createElement('a')
  a.href = url
  a.download = decodeURIComponent(nume)
  document.body.appendChild(a)
  a.click()
  a.remove()
  setTimeout(() => URL.revokeObjectURL(url), 10_000)
}
