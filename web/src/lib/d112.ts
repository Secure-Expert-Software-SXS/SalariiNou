import { useQuery } from '@tanstack/react-query'
import { api } from './api'
import type { ProblemaLuna } from './calcul'
import { Roluri, type Utilizator } from './sesiune'

// Declarația D112 a unei luni calculate (src/Salarii.Servicii/ServiciuD112.cs): ce conține și ce o oprește.

export interface ObligatieD112 {
  /** Codul obligației de plată din nomenclatorul ANAF (602 CAS, 412 CASS, 480 CAM ...). */
  cod: string
  denumire: string
  datorat: number
  dePlata: number
}

export interface IdentitateD112 {
  cui: string
  denumire: string
  codCaen: string
  casaSanatate: string
  adresa: string
  declarant: string
  functieDeclarant: string
}

export interface DeclaratieD112 {
  /** Prima zi a lunii declarate; lipsește când nicio lună nu e calculată în program. */
  luna: string | null
  /** Lunile calculate în acest program, de la cea mai nouă. */
  luniCalculate: string[]
  dataCalcul: string | null
  /** Nicio problemă: fișierul se poate descărca și ANAF l-ar primi. */
  sePoateDescarca: boolean
  numeFisier: string
  spital: IdentitateD112 | null
  /** Persoanele declarate (CNP-uri). */
  asigurati: number
  /** Persoanele cu contract de muncă. */
  salariati: number
  fondSalarii: number
  obligatii: ObligatieD112[]
  totalPlata: number
  probleme: ProblemaLuna[]
}

/** Tipurile de probleme pe care le pune serverul (ServiciuD112, VerificareD112). */
export const TipuriD112 = {
  DateleSpitalului: 'Datele spitalului pentru D112',
  CalculVechi: 'Luna nu e calculată la zi',
} as const

/** D112 a lunii (prima zi a ei); fără lună, cea mai nouă lună calculată. Se reface la fiecare deschidere a ecranului. */
export function useD112(luna: string | undefined) {
  return useQuery({
    queryKey: ['d112', luna ?? ''],
    queryFn: () => api.get<DeclaratieD112>(`/api/spital/declaratii/d112${luna ? `?luna=${luna}` : ''}`),
  })
}

/** Adresa fișierului XML (descărcarea o face browserul, cu cookie-ul sesiunii). */
export function adresaFisierD112(luna: string) {
  return `/api/spital/declaratii/d112/fisier?luna=${luna}`
}

/** Fișierul are CNP-urile tuturor: îl descarcă administratorul spitalului, salarizarea și contabilitatea. */
export function poateDescarcaDeclaratii(u: Utilizator | null | undefined): boolean {
  return !!u?.roluri.some((r) => r === Roluri.AdministratorSpital || r === Roluri.Salarizare || r === Roluri.Contabilitate)
}
