import { useQuery } from '@tanstack/react-query'
import { api } from './api'

// Conturile spitalului, pentru administratorul spitalului și pentru super-admin.

export type StareCont = 'Activ' | 'Blocat' | 'BlocatTemporar'

export interface Cont {
  id: string
  email: string
  numeComplet: string
  rol: string
  stare: StareCont
  /** Blocat temporar (după parole greșite) până la acest moment. */
  blocatPanaLa: string | null
  accesProvizoriu: boolean
  /** Contul celui logat: nu se schimbă și nu se blochează de aici. */
  esteEu: boolean
}

export interface ContCuParola {
  cont: Cont
  parolaProvizorie: string
}

/** Rolurile unui cont de spital, în ordinea din listă, cu ce poate face fiecare. */
export const RoluriSpital: { rol: string; nume: string; descriere: string }[] = [
  { rol: 'Salarizare', nume: 'Salarizare', descriere: 'Introduce datele, calculează și închide luna.' },
  { rol: 'Contabilitate', nume: 'Contabilitate', descriere: 'Vede datele și statele de plată; modifică doar rândurile notei contabile.' },
  { rol: 'Consultare', nume: 'Consultare', descriere: 'Doar vede datele.' },
  {
    rol: 'AdministratorSpital',
    nume: 'Administrator spital',
    descriere: 'Tot ce face salarizarea, plus conturile colegilor și valorile noi ale parametrilor legali.',
  },
]

/** Conturile unui spital, de la `adresa` (a spitalului logat sau, pentru super-admin, a unui spital anume). */
export function useConturi(adresa: string) {
  return useQuery({ queryKey: ['utilizatori', adresa], queryFn: () => api.get<Cont[]>(adresa) })
}
