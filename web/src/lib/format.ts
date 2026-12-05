const luni = ['ianuarie', 'februarie', 'martie', 'aprilie', 'mai', 'iunie', 'iulie', 'august', 'septembrie',
  'octombrie', 'noiembrie', 'decembrie']

/** „2026-09-01” → „septembrie 2026”. */
export function numeLuna(data: string): string {
  const [an, luna] = data.split('-').map(Number)
  return `${luni[luna - 1]} ${an}`
}

const lei = new Intl.NumberFormat('ro-RO', { minimumFractionDigits: 0, maximumFractionDigits: 2 })

/** Sumă în lei, cu separatorii din română (1.234,50). */
export function formatLei(suma: number): string {
  return lei.format(suma)
}
