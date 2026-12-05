import { numar } from './formular'

// Formula cotizației de sindicat (la sindicate și în setări), ca să nu fie scrisă de mână: „VenitBrut1 * 1 / 100”
// înseamnă 1% din venitul brut. Serverul o verifică la salvare.

export type FelCotizatie = 'brut' | 'baza' | 'fixa' | 'formula'

export function citesteFormula(formula: string): { fel: FelCotizatie; valoare: string } {
  const f = formula.trim()
  const procent = /^(VenitBrut1|SalBazaZl)\s*\*\s*(\d+(?:\.\d+)?)\s*\/\s*100$/i.exec(f)
  if (procent) return { fel: procent[1].toLowerCase() === 'venitbrut1' ? 'brut' : 'baza', valoare: procent[2].replace('.', ',') }
  if (/^\d+(\.\d+)?$/.test(f)) return { fel: 'fixa', valoare: f.replace('.', ',') }
  return { fel: 'formula', valoare: '' }
}

export function scrieFormula(fel: FelCotizatie, valoare: string, formula: string): string {
  const n = String(numar(valoare) ?? 0)
  if (fel === 'brut') return `VenitBrut1 * ${n} / 100`
  if (fel === 'baza') return `SalBazaZl * ${n} / 100`
  if (fel === 'fixa') return n
  return formula.trim()
}

/** Formula în cuvinte: „1% din venitul brut”, „25 lei pe lună”; 0 înseamnă că nu se calculează nimic. */
export function textFormula(formula: string, zero = 'fără cotizație calculată'): string {
  const c = citesteFormula(formula)
  if (c.fel === 'brut') return `${c.valoare}% din venitul brut`
  if (c.fel === 'baza') return `${c.valoare}% din salariul de bază`
  if (c.fel === 'fixa') return c.valoare === '0' ? zero : `${c.valoare} lei pe lună`
  return formula
}

export const explicatieFormula = 'Ex. VenitBrut1 * 1 / 100 (VenitBrut1: venitul brut fără concediile medicale).'
