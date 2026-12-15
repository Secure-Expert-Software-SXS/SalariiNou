import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'
import { api } from './api'
import { parametriRecapitulatie, type AlegereRecapitulatie } from './recapitulatie'
import { Roluri, type Utilizator } from './sesiune'

// Nota contabilă de salarii (src/Salarii.Servicii/Contabilitate/NotaContabila.cs, ServiciuNotaContabila).

export interface LinieNota {
  nr: number
  explicatie: string
  contDebit: string
  contCredit: string
  articolBugetar: string
  suma: number
}

export interface NotaParte {
  titlu: string
  linii: LinieNota[]
  total: number
}

export interface NotaContabilaLuna {
  luna: string
  dataCalcul: string
  filtru: string
  total: NotaParte
  peLocuri: NotaParte[]
  /** Sume ale lunii care nu sunt în niciun rând al notei sau sunt în mai multe. */
  probleme: string[]
}

export interface RaspunsNota {
  nota: NotaContabilaLuna
  luniCalculate: string[]
  locuriMunca: string[]
  surseFinantare: string[]
  /** Data închiderii, când luna e închisă și nota folosește rândurile de atunci. */
  randuriDeLaInchidere?: string | null
}

export type GrupaSuma = 'Venituri' | 'Retineri' | 'Spital' | 'Altele'

export const numeGrupa: Record<GrupaSuma, string> = {
  Venituri: 'Venituri (adunate dau venitul brut)',
  Retineri: 'Contribuții, impozit și rețineri din salariu',
  Spital: 'Contribuțiile spitalului',
  Altele: 'Alte sume',
}

export interface SumaNota {
  cod: string
  denumire: string
  grupa: GrupaSuma
  /** „Toate sporurile / reținerile care nu sunt alese în alt rând”. */
  toate: boolean
}

export interface RandNota {
  id: number
  ordine: number
  explicatie: string
  contDebit: string
  contCredit: string
  articolBugetar: string
  sume: string[]
  activ: boolean
}

export interface DefinitieNota {
  randuri: RandNota[]
  sume: SumaNota[]
}

export interface RandNotaDate {
  explicatie: string
  contDebit: string
  contCredit: string
  articolBugetar: string
  sume: string[]
  activ: boolean
}

/** Rândurile notei le modifică administratorul spitalului, salarizarea și contabilitatea. */
export function poateModificaNota(u: Utilizator | null | undefined): boolean {
  return !!u?.roluri.some((r) => r === Roluri.AdministratorSpital || r === Roluri.Salarizare || r === Roluri.Contabilitate)
}

export function useNotaContabila(a: AlegereRecapitulatie) {
  return useQuery({
    queryKey: ['nota-contabila', a.luna ?? '', a.loc ?? '', a.sursa ?? ''],
    queryFn: () => api.get<RaspunsNota>(`/api/spital/luna/nota-contabila${parametriRecapitulatie(a)}`),
    placeholderData: keepPreviousData,
  })
}

export function useDefinitieNota() {
  return useQuery({
    queryKey: ['nota-contabila-randuri'],
    queryFn: () => api.get<DefinitieNota>('/api/spital/nota-contabila/randuri'),
  })
}

export const salveazaRandNota = (id: number | undefined, d: RandNotaDate) =>
  id ? api.put<RandNota>(`/api/spital/nota-contabila/randuri/${id}`, d) : api.post<RandNota>('/api/spital/nota-contabila/randuri', d)

/** Mutarea unui rând sau pornirea din șablon; după ele se reîncarcă rândurile și nota. */
export function useSchimbareRanduri() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (c: { fel: 'muta'; id: number; sus: boolean } | { fel: 'sablon' }) =>
      c.fel === 'sablon'
        ? api.post<RandNota[]>('/api/spital/nota-contabila/sablon')
        : api.post<RandNota[]>(`/api/spital/nota-contabila/randuri/${c.id}/muta?sus=${c.sus}`),
    onSuccess: async (_, c) => {
      await Promise.all([qc.invalidateQueries({ queryKey: ['nota-contabila-randuri'] }), qc.invalidateQueries({ queryKey: ['nota-contabila'] })])
      if (c.fel === 'sablon') toast.success('Rândurile din șablon au fost puse. Verificați conturile și articolele.')
    },
    onError: (e) => toast.error(e instanceof Error ? e.message : 'Modificarea nu s-a putut salva.'),
  })
}
