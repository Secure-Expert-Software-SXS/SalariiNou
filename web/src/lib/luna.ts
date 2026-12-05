import { useQuery } from '@tanstack/react-query'
import type { ModCalculRetinere } from './angajati'
import { api } from './api'

// Datele unui angajat într-o lună (src/Salarii.Servicii/DateLuna.cs): pontajul (orele speciale), concediile, gărzile,
// primele și reținerile. Fiecare scriere răspunde cu luna actualizată.

export interface Perioada {
  deLa: string
  panaLa: string
}

export interface OreSpeciale {
  id: number
  deLa: string | null
  panaLa: string | null
  oreNoapte: number
  ore150: number
  ore200: number
  ore300: number
  oreDuble: number
  oreAbsente: number
  zileAbsenteNemotivate: number
  zileNelucrate: number
  orePenalizare: number
  zileRepaos: number
  modificabil: boolean
}

export interface Concediu {
  id: number
  tipConcediuId: number
  tip: string
  deLa: string | null
  panaLa: string | null
  zileLucratoare: number
  dinAnulTrecut: boolean
  marcaInlocuitor: number | null
  modificabil: boolean
}

export interface Garda {
  id: number
  tipGardaId: number
  tip: string
  data: string | null
  nrOre: number
  valoareSuplimentara: number
  nrLiniiOug63: number
  modificabil: boolean
}

export interface Retinere {
  id: number
  tipRetinereId: number | null
  tip: string
  modCalcul: ModCalculRetinere
  valoare: number
  deLa: string | null
  panaLa: string | null
  comision: number
  act: string
  destinatar: string
  modificabil: boolean
}

export interface Prima {
  id: number
  tipPrimaId: number | null
  tip: string
  data: string | null
  valoare: number
  modificabil: boolean
}

export interface LunaAngajat {
  marca: number
  nume: string
  luna: string
  modificabila: boolean
  perioadePontaj: Perioada[]
  oreSpeciale: OreSpeciale[]
  concedii: Concediu[]
  concediiMedicale: unknown[]
  garzi: Garda[]
  retineri: Retinere[]
  prime: Prima[]
}

export function useLunaAngajat(marca: number | null) {
  return useQuery({
    queryKey: ['luna-angajat', marca],
    queryFn: () => api.get<LunaAngajat>(`/api/spital/angajati/${marca}/luna`),
    enabled: marca !== null,
  })
}

/** Ce se reîncarcă după o modificare în luna unui angajat (calculul vechi nu mai e la zi). */
export function cheiLuna(marca: number): unknown[][] {
  return [['luna-angajat', marca], ['stat-de-plata'], ['inchidere']]
}

export const numeModCalculRetinere: Record<ModCalculRetinere, string> = {
  SumaFixa: 'sumă fixă',
  ProcentDinVenitulBrut: 'procent din venitul brut',
  ProcentDinSalariulTarifar: 'procent din salariul de încadrare',
  ProcentDinSalariulZilelorLucrate: 'procent din salariul zilelor lucrate',
  DinProgramulVechi: 'din programul vechi',
}
