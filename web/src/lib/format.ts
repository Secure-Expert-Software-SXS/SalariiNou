const luni = ['ianuarie', 'februarie', 'martie', 'aprilie', 'mai', 'iunie', 'iulie', 'august', 'septembrie',
  'octombrie', 'noiembrie', 'decembrie']

/** „2026-09-01” → „septembrie 2026”. */
export function numeLuna(data: string): string {
  const [an, luna] = data.split('-').map(Number)
  return `${luni[luna - 1]} ${an}`
}

const leiIntregi = new Intl.NumberFormat('ro-RO', { maximumFractionDigits: 0 })
const leiBani = new Intl.NumberFormat('ro-RO', { minimumFractionDigits: 2, maximumFractionDigits: 2 })

/** Sumă în lei, cu separatorii din română: „1.234” sau „1.234,50” (banii, când sunt, cu două cifre). */
export function formatLei(suma: number): string {
  return Number.isInteger(suma) ? leiIntregi.format(suma) : leiBani.format(suma)
}

/** „2026-09-14” → „14.09.2026”; gol pentru lipsă. */
export function formatData(data: string | null | undefined): string {
  if (!data) return ''
  const [an, luna, zi] = data.slice(0, 10).split('-')
  return `${zi}.${luna}.${an}`
}

/** Compară fără diacritice și fără majuscule (pentru căutare). */
export function normalizeaza(text: string): string {
  return text.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase()
}
