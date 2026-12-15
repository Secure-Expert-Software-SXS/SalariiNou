import { useRef } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { FieldValues, Path, UseFormReturn } from 'react-hook-form'
import { toast } from 'sonner'
import { EroareApi } from '@/lib/api'

// Trimiterea formularelor la API, cu greșelile serverului puse lângă câmpul lor, și citirea numerelor scrise.

/** „persoaneIntretinere[0].cnp” (cum scrie serverul) → „persoaneIntretinere.0.cnp” (cum numește formularul). */
function caleFormular(cheie: string): string {
  return cheie.replace(/\[(\d+)\]/g, '.$1')
}

/**
 * Trimiterea unui formular la API. Greșelile pe câmpuri se pun lângă câmpurile formularului; cele fără câmp pe ecran
 * (și mesajele simple) se întorc ca listă, pentru <ProblemeFormular>. După salvare se reîncarcă datele date în
 * `deReincarcat` și apare confirmarea.
 */
export function useTrimitere<T extends FieldValues, R>(
  form: UseFormReturn<T>,
  trimite: (date: T) => Promise<R>,
  {
    deReincarcat,
    confirmare = 'Modificarea a fost salvată.',
    dupa,
    laEroare,
  }: {
    deReincarcat: unknown[][]
    confirmare?: string
    dupa?: (r: R) => void
    /** Câmpurile cu greșeli de la server (căile din formular), în ordinea lor; ex. ca să se deschidă pasul lor. */
    laEroare?: (cai: string[]) => void
  },
) {
  const qc = useQueryClient()
  // Enter sau Ctrl+S apăsate de două ori pornesc o singură salvare (auditul, U4): starea mutației se vede abia la următoarea
  // desenare, deci a doua apăsare din aceeași clipă o găsea încă „nepornită”.
  const inCurs = useRef(false)
  const m = useMutation({
    mutationFn: trimite,
    onSettled: () => {
      inCurs.current = false
    },
    onSuccess: async (r) => {
      await Promise.all(deReincarcat.map((k) => qc.invalidateQueries({ queryKey: k })))
      toast.success(confirmare)
      dupa?.(r)
    },
    onError: (e) => {
      if (!(e instanceof EroareApi)) return
      const campuri = Object.keys(form.getValues())
      const cai: string[] = []
      for (const [cheie, mesaje] of Object.entries(e.campuri)) {
        const cale = caleFormular(cheie)
        if (campuri.includes(cale.split('.')[0])) {
          // Cursorul merge la primul câmp greșit, ca greșeala să se vadă și când formularul e lung.
          form.setError(cale as Path<T>, { type: 'server', message: mesaje.join(' ') }, { shouldFocus: cai.length === 0 && !laEroare })
          cai.push(cale)
        }
      }
      laEroare?.(cai)
    },
  })

  // Ce nu s-a putut pune lângă un câmp: mesajul simplu sau greșelile pe câmpuri care nu sunt în formular.
  let probleme: string[] = []
  if (m.error instanceof EroareApi) {
    const campuri = Object.keys(form.getValues())
    const faraCamp = Object.entries(m.error.campuri)
      .filter(([cheie]) => !campuri.includes(caleFormular(cheie).split('.')[0]))
      .flatMap(([, mesaje]) => mesaje)
    probleme = Object.keys(m.error.campuri).length === 0 ? [m.error.message] : faraCamp
  } else if (m.error) {
    probleme = ['Modificarea nu s-a putut salva. Încercați din nou.']
  }

  return {
    trimite: form.handleSubmit(
      (date) => {
        if (inCurs.current) return
        inCurs.current = true
        m.mutate(date)
      },
      (erori) => laEroare?.(caiErori(erori)),
    ),
    seSalveaza: m.isPending,
    probleme,
  }
}

/** Căile câmpurilor cu greșeli („persoana.nume”, „sporuri.0.sporId”), în ordinea formularului. */
function caiErori(erori: object, prefix = ''): string[] {
  return Object.entries(erori).flatMap(([cheie, e]) => {
    if (!e || typeof e !== 'object') return []
    const cale = cheie === 'root' ? prefix.replace(/\.$/, '') : `${prefix}${cheie}`
    return 'message' in e && 'type' in e ? [cale] : caiErori(e, `${cale}.`)
  })
}

/** Gol → null, altfel textul (pentru datele calendaristice și câmpurile opționale). */
export function sauNull(text: string | null | undefined): string | null {
  return text && text.trim() !== '' ? text.trim() : null
}

/** Regula pentru un câmp cu număr: gol e voie (dacă nu e cerut), text care nu e număr nu. */
export const esteNumar = (text: string) =>
  !text.trim() || numar(text) !== null || 'Scrieți un număr, de exemplu 1250,50.'

/** Numărul scris de utilizator (acceptă și virgula zecimală); gol → null. */
export function numar(text: string | number | null | undefined): number | null {
  if (text === null || text === undefined) return null
  if (typeof text === 'number') return Number.isNaN(text) ? null : text
  let t = text.trim().replace(/\s/g, '')
  // „1.234,50” (cu separator de mii) sau „1234,5”: virgula e zecimala, punctele dinaintea ei sunt mii.
  if (t.includes(',')) t = t.replace(/\./g, '').replace(',', '.')
  // „36.000” sau „1.250.000”: în română punctul urmat de grupe de câte trei cifre desparte miile (nu e 36 de lei).
  else if (/^-?\d{1,3}(\.\d{3})+$/.test(t)) t = t.replace(/\./g, '')
  const n = Number(t)
  // Text care nu e număr („abc”) → null, ca serverul să spună ce lipsește.
  return t === '' || Number.isNaN(n) ? null : n
}
