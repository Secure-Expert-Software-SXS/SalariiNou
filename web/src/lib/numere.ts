// Numerele scrise de om, ca în România: virgula e zecimala, punctul desparte miile.

/** Numărul scris de utilizator (acceptă și virgula zecimală); gol → null. */
export function numar(text: string | number | null | undefined): number | null {
  if (text === null || text === undefined) return null
  if (typeof text === 'number') return Number.isNaN(text) ? null : text
  let t = text.trim().replace(/\s/g, '')
  // „1.234,50” (cu separator de mii) sau „1234,5”: virgula e zecimala, punctele dinaintea ei sunt mii.
  if (t.includes(',')) t = t.replace(/\./g, '').replace(',', '.')
  // „36.000” sau „1.250.000”: în română punctul urmat de grupe de câte trei cifre desparte miile (nu e 36 de lei).
  // „0.500” nu: înaintea miilor nu stă un 0 singur, deci e o zecimală scrisă cu punct (auditul, U2).
  else if (/^-?(?!0\.)\d{1,3}(\.\d{3})+$/.test(t)) t = t.replace(/\./g, '')
  const n = Number(t)
  // Text care nu e număr („abc”) → null, ca serverul să spună ce lipsește.
  return t === '' || Number.isNaN(n) ? null : n
}

/**
 * Cum se rescrie un număr după ieșirea din câmp, ca omul să vadă ce a înțeles programul: un număr scris cu punct sau cu
 * zecimale apare românește, cu virgulă și cel puțin două zecimale („2.125” → „2125,00”, „0.5” → „0,50”); un întreg scris
 * simplu rămâne cum e. Null = nu se schimbă nimic (gol sau nu e număr; mesajul îl dă verificarea câmpului).
 */
export function numarRomanesc(text: string): string | null {
  const t = text.trim()
  const n = numar(t)
  if (n === null || t === '') return null
  if (!t.includes('.') && Number.isInteger(n)) return null
  return n.toLocaleString('ro-RO', { minimumFractionDigits: 2, maximumFractionDigits: 6, useGrouping: false })
}
