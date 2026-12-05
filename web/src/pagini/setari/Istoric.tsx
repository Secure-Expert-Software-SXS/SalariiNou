import { useState } from 'react'
import { Button } from '@/components/ui/button'
import { formatData } from '@/lib/format'

export interface Perioada {
  valabilDeLa: string
  valabilPanaLa: string | null
  text: string
}

/** Perioada în cuvinte: „din 01.10.2026” sau „de la 01.01.2024 până la 30.06.2024”. */
export function textPerioada(deLa: string, panaLa: string | null) {
  return panaLa ? `de la ${formatData(deLa)} până la ${formatData(panaLa)}` : `din ${formatData(deLa)}`
}

/**
 * Toate valorile unei setări sau ale unui parametru, cu perioada fiecăreia (cea mai nouă prima). Se arată la cerere,
 * doar când există mai mult de o perioadă.
 */
export function Istoric({ perioade, id }: { perioade: Perioada[]; id: string }) {
  const [deschis, setDeschis] = useState(false)
  if (perioade.length < 2) return null
  return (
    <div className="space-y-1">
      <Button
        variant="link"
        size="sm"
        className="h-auto px-0 text-muted-foreground"
        aria-expanded={deschis}
        aria-controls={id}
        onClick={() => setDeschis(!deschis)}
      >
        {deschis ? 'Ascunde valorile de dinainte' : `Toate valorile (${perioade.length})`}
      </Button>
      {deschis && (
        <ul id={id} className="space-y-0.5 text-sm text-muted-foreground">
          {perioade.map((p) => (
            <li key={p.valabilDeLa}>
              <span className="cifre">{textPerioada(p.valabilDeLa, p.valabilPanaLa)}</span>: {p.text}
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
