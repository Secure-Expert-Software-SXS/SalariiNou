import { useQuery } from '@tanstack/react-query'
import { api } from './api'
import type { SchimbareParametru } from './setari'

// Parametrii legali centrali (super-admin): șablonul programului cu valorile adăugate în administrare, trimise la
// toate spitalele.

export interface ParametruCentral {
  cod: string
  denumire: string
  unitate: string
  /** Valoarea din luna curentă (null = nu se aplică acum). */
  valoare: number | null
  /** Toate perioadele, cea mai nouă prima; dinAdministrare: valoarea a fost adăugată aici, nu vine din program. */
  istoric: { valabilDeLa: string; valabilPanaLa: string | null; valoare: number; dinAdministrare: boolean }[]
}

export interface ParametriCentrali {
  luna: string
  /** De la această lună are programul valorile legale. */
  inceputSablon: string
  grupe: { titlu: string; parametri: ParametruCentral[] }[]
  ultimaTrimitere: string | null
  trimisDe: string | null
}

export interface SpitalTrimitere {
  cod: string
  nume: string
  /** Prima lună deschisă (null = spitalul nu are luni închise). */
  dinLuna: string | null
  schimbari: SchimbareParametru[]
  /** De ce nu primește nimic (dezactivat, neconfigurat). */
  observatie: string | null
}

export interface Trimitere {
  spitale: SpitalTrimitere[]
  /** Când s-a trimis (null = doar verificare). */
  data: string | null
}

export const cheieParametriCentrali = ['admin-parametri']

export function useParametriCentrali() {
  return useQuery({ queryKey: cheieParametriCentrali, queryFn: () => api.get<ParametriCentrali>('/api/admin/parametri') })
}

export const verificaTrimiterea = () => api.get<Trimitere>('/api/admin/parametri/trimitere')
export const trimiteLaSpitale = () => api.post<Trimitere>('/api/admin/parametri/trimitere')
