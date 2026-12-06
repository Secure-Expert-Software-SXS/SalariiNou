import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, EroareApi } from './api'

export const Roluri = {
  SuperAdmin: 'SuperAdmin',
  AdministratorSpital: 'AdministratorSpital',
  Salarizare: 'Salarizare',
  Contabilitate: 'Contabilitate',
  Consultare: 'Consultare',
} as const

export const NumeRol: Record<string, string> = {
  SuperAdmin: 'Administrare generală',
  AdministratorSpital: 'Administrator spital',
  Salarizare: 'Salarizare',
  Contabilitate: 'Contabilitate',
  Consultare: 'Consultare',
}

export interface Utilizator {
  email: string
  numeComplet: string | null
  roluri: string[]
  spital: { cod: string; nume: string } | null
  /** Are parola provizorie dată de administrator: până la o parolă nouă poate doar să și-o schimbe. */
  accesProvizoriu: boolean
}

/** Contul logat; null dacă nu e nimeni logat. */
export function useEu() {
  return useQuery({
    queryKey: ['eu'],
    queryFn: async () => {
      try {
        return await api.get<Utilizator>('/api/eu')
      } catch (e) {
        if (e instanceof EroareApi && e.status === 401) return null
        throw e
      }
    },
    staleTime: 5 * 60_000,
  })
}

/** Poate modifica datele spitalului (administratorul spitalului și salarizarea). */
export function poateScrie(u: Utilizator | null | undefined): boolean {
  return !!u?.roluri.some((r) => r === Roluri.AdministratorSpital || r === Roluri.Salarizare)
}

/** Administratorul spitalului (ex. poate adăuga o valoare nouă a unui parametru legal). */
export function esteAdministratorSpital(u: Utilizator | null | undefined): boolean {
  return !!u?.roluri.includes(Roluri.AdministratorSpital)
}

export function useLogare() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (d: { email: string; parola: string }) => api.post<void>('/api/autentificare/logare', d),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['eu'] }),
  })
}

export function useIesire() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: () => api.post<void>('/api/autentificare/iesire'),
    onSettled: () => qc.clear(),
  })
}
