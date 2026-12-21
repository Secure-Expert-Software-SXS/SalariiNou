import { useQuery } from '@tanstack/react-query'
import { api } from './api'

// „Migrare Postgre” (super-admin): toate bazele de pe serverul principal (Supabase), copiate pe PostgreSQL-ul local.

export interface BazaMigrare {
  baza: string
  /** Codul spitalului; null = catalogul (spitalele și conturile). */
  spital: string | null
  existaPePostgres: boolean
}

export interface StareMigrarePostgres {
  configurata: boolean
  /** Serverul PostgreSQL (adresa și utilizatorul, fără parolă). */
  server: string | null
  baze: BazaMigrare[]
  /** De ce nu se poate face acum (setarea lipsește, serverul nu răspunde). */
  problema: string | null
  ultima: { data: string; reusita: boolean; mesaj: string | null } | null
}

export const cheieMigrarePostgres = ['admin', 'migrare-postgres'] as const

export function useMigrarePostgres() {
  return useQuery({ queryKey: cheieMigrarePostgres, queryFn: () => api.get<StareMigrarePostgres>('/api/admin/migrare-postgres') })
}

export function migreaza() {
  return api.post<{ linii: string[] }>('/api/admin/migrare-postgres')
}
