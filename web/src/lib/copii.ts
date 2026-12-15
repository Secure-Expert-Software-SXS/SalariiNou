import { useQuery } from '@tanstack/react-query'
import { api } from './api'
import { formatDataOra } from './format'

// Starea copiilor de siguranță (src/Salarii.Catalog/Copii/StareCopii.cs): /api/admin/copii pentru super-admin,
// /api/spital/copii pentru administratorul spitalului.

export type FelAvertismentCopii = 'FaraCopie' | 'CopieVeche' | 'CopieNereusita' | 'FaraProba' | 'ProbaVeche' | 'ProbaNereusita' | 'RezervaChei'

export interface AvertismentCopii {
  fel: FelAvertismentCopii
  data: string | null
  mesaj: string | null
}

export interface StareCopii {
  /** Copiile le face programul (pe serverul spitalului). Altfel nu se arată nimic. */
  configurat: boolean
  ultimaCopie: string | null
  octetiUltimaCopie: number | null
  ultimaProba: string | null
  avertismente: AvertismentCopii[]
}

export function useStareCopii(adresa: '/api/admin/copii' | '/api/spital/copii', activ = true) {
  return useQuery({ queryKey: ['copii', adresa], queryFn: () => api.get<StareCopii>(adresa), enabled: activ })
}

export interface StareCertificat {
  expiraLa: string
  zileRamase: number
}

/** Certificatul https: `stare` e gol cât mai are peste 30 de zile (sau nu e al programului). */
export function useCertificat(adresa: '/api/admin/certificat' | '/api/spital/certificat') {
  return useQuery({ queryKey: ['certificat', adresa], queryFn: () => api.get<{ stare: StareCertificat | null }>(adresa), staleTime: 60 * 60 * 1000 })
}

/** Ce nu e în ordine, în cuvinte. */
export function textAvertisment(a: AvertismentCopii): string {
  const data = a.data ? formatDataOra(a.data) : ''
  const motiv = a.mesaj ? ` Motivul: ${a.mesaj}` : ''
  switch (a.fel) {
    case 'FaraCopie':
      return 'Nu s-a făcut încă nicio copie de siguranță a datelor.'
    case 'CopieVeche':
      return `Ultima copie de siguranță bună e din ${data}. Copia de noapte nu s-a mai făcut de atunci.`
    case 'CopieNereusita':
      return `Copia de siguranță din ${data} nu s-a făcut.${motiv}`
    case 'FaraProba':
      return 'Nu s-a făcut încă nicio probă de refacere a copiilor (se face singură, la 4 săptămâni).'
    case 'ProbaVeche':
      return `Ultima probă de refacere reușită e din ${data}; ar trebui făcută singură la 4 săptămâni.`
    case 'ProbaNereusita':
      return `Proba de refacere din ${data} nu a reușit: copia nu s-a putut reface.${motiv}`
    case 'RezervaChei':
      return `Cheile de criptare nu sunt păstrate și în afara serverului: dacă discul lui se strică, copiile și CNP-urile nu se mai pot citi.${motiv}`
  }
}

/** „2,3 MB” sau „207 KB”. */
export function marimeCopie(octeti: number): string {
  if (octeti >= 1024 * 1024) return `${(octeti / (1024 * 1024)).toLocaleString('ro-RO', { maximumFractionDigits: 1 })} MB`
  return `${Math.max(1, Math.round(octeti / 1024))} KB`
}
