import { useEffect, useId } from 'react'

// Formularele cu date scrise și nesalvate de pe ecran. Cât există unul, ieșirea din ecran (alt meniu, altă secțiune, alt
// angajat cu Alt+săgeți, F5, închiderea ferestrei) cere confirmare (auditul, U1). Formularele care trec prin
// `useTrimitere` se înscriu singure.

const nesalvate = new Set<string>()

export function areNesalvate(): boolean {
  return nesalvate.size > 0
}

/** Formularul `id` nu mai are nimic nesalvat (imediat, fără să aștepte desenarea următoare: salvarea poate naviga). */
export function marcheazaSalvat(id: string) {
  nesalvate.delete(id)
}

/** Înscrie formularul cât are date nesalvate; îl scoate la salvare sau când dispare de pe ecran. Întoarce id-ul lui. */
export function useNesalvat(nesalvat: boolean): string {
  const id = useId()
  useEffect(() => {
    if (nesalvat) nesalvate.add(id)
    else nesalvate.delete(id)
    return () => {
      nesalvate.delete(id)
    }
  }, [id, nesalvat])
  return id
}

// F5 sau închiderea ferestrei: browserul întreabă cu mesajul lui.
window.addEventListener('beforeunload', (e) => {
  if (areNesalvate()) e.preventDefault()
})
