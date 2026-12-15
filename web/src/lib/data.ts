// Datele scrise ca în România (15.09.2026): citirea textului tastat și verificarea din formulare.

const doua = (n: number) => String(n).padStart(2, '0')

/** „2026-09-15” → „15.09.2026”; altceva rămâne cum e. */
export function dataRo(iso: string | null | undefined): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(iso ?? '')
  return m ? `${m[3]}.${m[2]}.${m[1]}` : (iso ?? '')
}

/**
 * Data tastată → „2026-09-15”, sau null dacă nu e o dată. Merge: 15.09.2026, 15.9.2026, 15/09/2026, 15.09.26,
 * 15092026, 150926, 15.09 (anul dat sau, fără el, cel mai apropiat de azi) și forma 2026-09-15.
 * Anul din două cifre e din secolul acesta doar până la 10 ani în viitor: „98” e 1998 (o angajare, o naștere), nu 2098
 * (auditul, U9).
 */
export function citesteData(text: string, anImplicit?: number, azi = new Date()): string | null {
  const t = text.trim()
  if (!t) return null
  let z: number, l: number, a: number
  let m = /^(\d{4})-(\d{1,2})-(\d{1,2})$/.exec(t)
  if (m) [a, l, z] = [Number(m[1]), Number(m[2]), Number(m[3])]
  else if ((m = /^(\d{1,2})[./\- ](\d{1,2})(?:[./\- ](\d{2}|\d{4}))?$/.exec(t))) {
    z = Number(m[1])
    l = Number(m[2])
    a = m[3] === undefined ? (anImplicit ?? anulCelMaiApropiat(z, l, azi)) : Number(m[3])
  } else if ((m = /^(\d{2})(\d{2})(\d{2}|\d{4})$/.exec(t))) [z, l, a] = [Number(m[1]), Number(m[2]), Number(m[3])]
  else return null
  if (a < 100) a += a + 2000 > azi.getFullYear() + 10 ? 1900 : 2000
  const d = new Date(a, l - 1, z)
  if (d.getFullYear() !== a || d.getMonth() !== l - 1 || d.getDate() !== z) return null
  return `${a}-${doua(l)}-${doua(z)}`
}

/**
 * Anul pentru o zi scrisă fără an: cel care o pune cel mai aproape de azi. În ianuarie 2027, „15.12” e 15.12.2026
 * (luna de lucru e încă decembrie), nu 15.12.2027 (auditul, U9).
 */
function anulCelMaiApropiat(z: number, l: number, azi: Date): number {
  const an = azi.getFullYear()
  const distanta = (a: number) => Math.abs(new Date(a, l - 1, z).getTime() - azi.getTime())
  return [an - 1, an, an + 1].reduce((cel, a) => (distanta(a) < distanta(cel) ? a : cel))
}

/** Regula de verificare pentru câmpurile de dată (se pune la `register`, alături de `required`). */
export function esteData(v: string | undefined): true | string {
  return !v || /^\d{4}-\d{2}-\d{2}$/.test(v) || 'Data nu e corectă: scrieți ziua, luna și anul, de exemplu 15.09.2026.'
}
