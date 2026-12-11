import { useQuery } from '@tanstack/react-query'
import { Download } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router'
import { Alegere, Camp } from '@/components/formular'
import { Button, buttonVariants } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { api, descarca } from '@/lib/api'
import { formatLei, numeLuna } from '@/lib/format'
import { cn } from '@/lib/utils'

// Fluturașii unui angajat, din fișa lui: luna aleasă dintre cele calculate, pe ecran și în PDF (ca cei din statul de plată).

interface Linie {
  denumire: string
  detaliu: string
  suma: number | null
}

interface Fluturas {
  marca: number
  nume: string
  functie: string
  locMunca: string
  salariuIncadrare: number
  venituri: Linie[]
  venitBrut: number
  retineri: Linie[]
  dePlata: number
  card: number
  numerar: number
}

export function Fluturasi({ marca }: { marca: number }) {
  const luni = useQuery({ queryKey: ['fluturasi-luni', marca], queryFn: () => api.get<string[]>(`/api/spital/luna/fluturasi/luni?marca=${marca}`) })
  const [aleasa, setAleasa] = useState<string | null>(null)
  const luna = aleasa ?? luni.data?.[0] ?? null
  const fluturas = useQuery({
    queryKey: ['fluturas', marca, luna],
    queryFn: () => api.get<Fluturas[]>(`/api/spital/luna/fluturasi/date?luna=${luna}&marca=${marca}`),
    enabled: luna !== null,
  })
  const [lucreaza, setLucreaza] = useState(false)
  const [eroare, setEroare] = useState<string | null>(null)

  if (luni.isError) return <p className="text-destructive">{luni.error.message}</p>
  if (!luni.data) return <Skeleton className="h-64" aria-label="Se încarcă fluturașii" />
  if (luni.data.length === 0 || luna === null) {
    return (
      <div className="space-y-3 rounded-lg border bg-card p-5">
        <p>Angajatul nu are încă salariul calculat în nicio lună.</p>
        <p className="text-sm text-muted-foreground">Fluturașul apare aici după calculul lunii.</p>
        <Link to="/calcul" className={cn(buttonVariants({ variant: 'outline' }), 'h-9')}>Calculul lunii</Link>
      </div>
    )
  }

  const f = fluturas.data?.[0]
  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end gap-3">
        <Camp id="fluturas-luna" eticheta="Luna">
          <Alegere id="fluturas-luna" className="w-52" value={luna} onChange={(e) => setAleasa(e.target.value)}>
            {luni.data.map((l) => <option key={l} value={l}>{numeLuna(l)}</option>)}
          </Alegere>
        </Camp>
        <Button variant="outline" className="h-9" disabled={lucreaza || !f}
          onClick={async () => {
            setEroare(null)
            setLucreaza(true)
            try {
              await descarca(`/api/spital/luna/fluturasi?luna=${luna}&marca=${marca}`)
            } catch (e) {
              setEroare(e instanceof Error ? e.message : 'Fluturașul nu s-a putut face.')
            } finally {
              setLucreaza(false)
            }
          }}>
          <Download />
          {lucreaza ? 'Se pregătește…' : 'Fluturașul în PDF'}
        </Button>
        {eroare && <p role="alert" className="text-sm text-destructive">{eroare}</p>}
      </div>

      {fluturas.isError ? (
        <p className="text-destructive">{fluturas.error.message}</p>
      ) : !fluturas.data ? (
        <Skeleton className="h-64" aria-label="Se încarcă fluturașul" />
      ) : !f ? (
        <p className="text-muted-foreground">Angajatul nu are salariul calculat în {numeLuna(luna)}.</p>
      ) : (
        <section aria-label={`Fluturașul din ${numeLuna(luna)}`} className="max-w-2xl rounded-lg border bg-card">
          <header className="border-b px-5 py-3">
            <h2 className="text-lg font-semibold first-letter:uppercase">{numeLuna(luna)}</h2>
            <p className="text-sm text-muted-foreground">
              {f.functie}, {f.locMunca}; salariul de încadrare <span className="cifre">{formatLei(f.salariuIncadrare)}</span> lei
            </p>
          </header>
          <Linii titlu="Venituri" linii={f.venituri} total="Venit brut" suma={f.venitBrut} />
          <Linii titlu="Contribuții, impozit și rețineri" linii={f.retineri} />
          <dl className="space-y-1 border-t bg-muted/50 px-5 py-3">
            <div className="flex justify-between gap-4 text-base font-semibold">
              <dt>De plată</dt>
              <dd className="cifre">{formatLei(f.dePlata)} lei</dd>
            </div>
            {f.card !== 0 && f.numerar !== 0 && (
              <>
                <div className="flex justify-between gap-4 text-sm text-muted-foreground"><dt>pe card</dt><dd className="cifre">{formatLei(f.card)}</dd></div>
                <div className="flex justify-between gap-4 text-sm text-muted-foreground"><dt>în numerar</dt><dd className="cifre">{formatLei(f.numerar)}</dd></div>
              </>
            )}
          </dl>
        </section>
      )}
    </div>
  )
}

function Linii({ titlu, linii, total, suma }: { titlu: string; linii: Linie[]; total?: string; suma?: number }) {
  return (
    <div className="border-t px-5 py-3 first:border-t-0">
      <h3 className="mb-1 text-sm font-semibold text-muted-foreground">{titlu}</h3>
      <dl className="space-y-0.5 text-sm">
        {linii.map((l, i) => (
          <div key={i} className="flex justify-between gap-4">
            <dt>
              {l.denumire}
              {l.detaliu && <span className="ml-2 text-muted-foreground">{l.detaliu}</span>}
            </dt>
            <dd className="cifre">{l.suma === null ? '' : formatLei(l.suma)}</dd>
          </div>
        ))}
        {total && suma !== undefined && (
          <div className="flex justify-between gap-4 border-t pt-1 font-semibold">
            <dt>{total}</dt>
            <dd className="cifre">{formatLei(suma)}</dd>
          </div>
        )}
      </dl>
    </div>
  )
}
