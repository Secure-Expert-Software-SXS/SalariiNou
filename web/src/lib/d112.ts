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
  /** Declarația arătată (și cea care se descarcă) e rectificativă. */
  rectificativa: boolean
  /** Motivul rectificativei (tip_rec); null = rectificativă obișnuită. */
  tipRec: number | null
  motiveRectificativa: MotivRectificativa[]
  /** D112 descărcate din program pentru luna aceasta, cea mai nouă prima. */
  descarcari: DescarcareD112[]
  /** La rectificativă: descărcarea cu care se compară. */
  comparatCu: DescarcareD112 | null
  schimbari: SchimbareD112[]
  diferenteObligatii: DiferentaObligatie[]
}

export interface MotivRectificativa {
  cod: number | null
  denumire: string
}

export interface DescarcareD112 {
  data: string
  rectificativa: boolean
  tipRec: number | null
  utilizator: string
  numeFisier: string
  totalPlata: number
}

/** Ce schimbă rectificativa la o persoană față de declarația descărcată înainte. */
export interface SchimbareD112 {
  marca: number
  nume: string
  fel: 'Adaugat' | 'Scos' | 'CnpCorectat' | 'NumeCorectat' | 'DateSchimbate'
  mesaj: string
}

export interface DiferentaObligatie {
  cod: string
  denumire: string
  inainte: number
  acum: number
}

/** Un certificat medical plătit în lună, cu datele care se declară în D112 (se pot corecta și într-o lună închisă). */
export interface CertificatD112 {
  id: number
  marca: number
  nume: string
  tip: string
  codIndemnizatie: string
  deLa: string | null
  panaLa: string | null
  continuare: boolean
  seria: string
  numar: string
  dataCertificat: string | null
  cnpCopil: string
  codDiagnostic: string
  codUrgenta: string
  codBoalaContagioasa: string
  nrAvizMedicExpert: string
  cereCnpCopil: boolean
  cereCodUrgenta: boolean
  cereCodBoalaContagioasa: boolean
  seriaInitial: string
  numarInitial: string
  /** În continuarea unui certificat care nu e în program: prima zi a celui inițial se scrie de mână (Data_CMI în D112). */
  cereDataInitial: boolean
  dataInceputInitial: string | null
}

export interface DateDeclarareCertificat {
  seria: string
  numar: string
  dataCertificat: string | null
  cnpCopil: string
  codDiagnostic: string
  codUrgenta: string
  codBoalaContagioasa: string
  nrAvizMedicExpert: string
  dataInceputInitial: string | null
}

/** Tipurile de probleme pe care le pune serverul (ServiciuD112, VerificareD112). */
export const TipuriD112 = {
  DateleSpitalului: 'Datele spitalului pentru D112',
  CalculVechi: 'Luna nu e calculată la zi',
} as const

/** Felul declarației ales: fără alegere, serverul propune rectificativa dacă luna are deja o D112 descărcată. */
export interface FelD112 {
  rectificativa?: boolean
  tip?: number | null
}

function parametri(luna: string | undefined, fel: FelD112) {
  const p = new URLSearchParams()
  if (luna) p.set('luna', luna)
  if (fel.rectificativa !== undefined) p.set('rectificativa', String(fel.rectificativa))
  if (fel.rectificativa && fel.tip) p.set('tip', String(fel.tip))
  const text = p.toString()
  return text ? `?${text}` : ''
}

/** D112 a lunii (prima zi a ei); fără lună, cea mai nouă lună calculată. Se reface la fiecare deschidere a ecranului. */
export function useD112(luna: string | undefined, fel: FelD112 = {}) {
  return useQuery({
    queryKey: ['d112', luna ?? '', fel.rectificativa ?? null, fel.tip ?? null],
    queryFn: () => api.get<DeclaratieD112>(`/api/spital/declaratii/d112${parametri(luna, fel)}`),
  })
}

/** Adresa fișierului XML; fiecare descărcare se ține minte (pentru rectificativele de mai târziu). */
export function adresaFisierD112(luna: string, fel: FelD112 = {}) {
  return `/api/spital/declaratii/d112/fisier${parametri(luna, fel)}`
}

/** Certificatele medicale plătite în lună, cu datele de declarat. */
export function useCertificateD112(luna: string | null, activ: boolean) {
  return useQuery({
    queryKey: ['certificate-d112', luna ?? ''],
    queryFn: () => api.get<CertificatD112[]>(`/api/spital/luna/certificate-d112?luna=${luna}`),
    enabled: activ && !!luna,
  })
}

/** Fișierul are CNP-urile tuturor: îl descarcă administratorul spitalului, salarizarea și contabilitatea. */
export function poateDescarcaDeclaratii(u: Utilizator | null | undefined): boolean {
  return !!u?.roluri.some((r) => r === Roluri.AdministratorSpital || r === Roluri.Salarizare || r === Roluri.Contabilitate)
}
