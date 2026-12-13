import { useQuery } from '@tanstack/react-query'
import { api } from './api'
import type { ProblemaLuna } from './calcul'

// Declarația D100 a unei luni calculate (src/Salarii.Servicii/ServiciuD100.cs): vărsământul pentru persoanele cu
// handicap neîncadrate (obligația 810).

/** Socoteala lunii, cu aceleași cifre ca lista lunară „Vărsământul pentru persoanele cu handicap”. */
export interface FondHandicap {
  numarMediuAngajati: number
  numarMediuCuHandicap: number
  pragAngajati: number
  /** Sub prag spitalul nu datorează vărsământul. */
  subPrag: boolean
  procentAngajati: number
  locuriObligatorii: number
  locuriNeocupate: number
  salariuMinim: number
  suma: number
}

export interface DeclaratieD100 {
  /** Prima zi a lunii declarate; lipsește când nicio lună nu e calculată în program. */
  luna: string | null
  luniCalculate: string[]
  /** E ceva de plată și nicio problemă: fișierul se poate descărca. */
  sePoateDescarca: boolean
  numeFisier: string
  cui: string
  denumire: string
  adresa: string
  declarant: string
  functieDeclarant: string
  fond: FondHandicap | null
  /** Data plății (25 a lunii următoare), ca în declarație: zz.ll.aaaa. */
  scadenta: string
  numarEvidenta: string
  probleme: ProblemaLuna[]
}

/** D100 a lunii (prima zi a ei); fără lună, cea mai nouă lună calculată. */
export function useD100(luna: string | undefined) {
  return useQuery({
    queryKey: ['d100', luna ?? ''],
    queryFn: () => api.get<DeclaratieD100>(`/api/spital/declaratii/d100${luna ? `?luna=${luna}` : ''}`),
  })
}

/** Adresa fișierului XML (descărcarea o face browserul, cu cookie-ul sesiunii). */
export function adresaFisierD100(luna: string) {
  return `/api/spital/declaratii/d100/fisier?luna=${luna}`
}
