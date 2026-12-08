import { useQuery } from '@tanstack/react-query'
import { api } from './api'

// Prima lună de verificare (src/Salarii.Servicii/PrimaLuna/ServiciuComparare.cs): sumele plătite înainte, față de
// calculul programului nou.

export interface TotalComparat {
  suma: string
  /** La câți angajați s-a comparat suma (0 = nu era în sumele de dinainte). */
  angajati: number
  inainte: number
  acum: number
}

export interface Diferenta {
  marca: number
  nume: string
  suma: string
  inainte: number
  acum: number
  diferenta: number
  /** Greșeala programului vechi care o explică; lipsește = de verificat. */
  explicatie: string | null
}

export interface AngajatComparat {
  marca: number
  nume: string
}

export interface ComparareLuna {
  luna: string
  /** Spitalul n-a închis încă nicio lună în programul nou. */
  primaLuna: boolean
  deschisa: boolean
  dataCalcul: string | null
  /** De unde vin sumele de dinainte („Programul vechi”, „Fișier Excel”); lipsește = nu s-au încărcat. */
  sursa: string | null
  dataSume: string | null
  comparati: number
  identici: number
  explicati: number
  neexplicati: number
  totaluri: TotalComparat[]
  diferente: Diferenta[]
  doarInainte: AngajatComparat[]
  doarAcum: AngajatComparat[]
}

export interface ProblemaFisier {
  foaie: string
  rand: number | null
  coloana: string | null
  mesaj: string
}

export interface IncarcareSume {
  luna: string
  salvati: number
  probleme: ProblemaFisier[]
}

export const SursaProgramVechi = 'Programul vechi'

export function useComparare() {
  return useQuery({ queryKey: ['comparare'], queryFn: () => api.get<ComparareLuna>('/api/spital/luna/comparare') })
}

/** Spitalul e în prima lună în program (n-a închis nicio lună): meniul arată compararea cu plata de dinainte. */
export function usePrimaLuna(activ: boolean) {
  const q = useQuery({
    queryKey: ['rezumat'],
    queryFn: () => api.get<{ primaLuna: boolean }>('/api/spital/rezumat'),
    enabled: activ,
  })
  return q.data?.primaLuna === true
}
