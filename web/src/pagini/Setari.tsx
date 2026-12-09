import { type ReactNode, useState } from 'react'
import { useSearchParams } from 'react-router'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { useNomenclatoare } from '@/lib/angajati'
import { normalizeaza, numeLuna } from '@/lib/format'
import { esteAdministratorSpital, poateScrie, useEu } from '@/lib/sesiune'
import { useParametriLegali, useSetari } from '@/lib/setari'
import { cn } from '@/lib/utils'
import { ParametriLegali } from './setari/ParametriLegali'
import { SetareRand } from './setari/SetareRand'

const PARAMETRI = 'parametri-legali'
const cheie = (titlu: string) => normalizeaza(titlu).replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')

/**
 * Setările spitalului (pe grupe, se pot schimba din luna de lucru înainte) și parametrii legali (administratorul spitalului
 * poate adăuga o valoare nouă).
 * Grupa aleasă stă în adresă: ?grupa=contributii.
 */
export function Setari() {
  const setari = useSetari()
  const nom = useNomenclatoare()
  const eu = useEu().data
  const scrie = poateScrie(eu)
  const [parametri, setParametri] = useSearchParams()
  const aleasa = parametri.get('grupa')
  const legali = useParametriLegali()
  const [deschis, setDeschis] = useState<string | null>(null)

  const eroare = setari.error ?? nom.error
  if (eroare) {
    return (
      <Ecran>
        <p className="text-destructive">{eroare.message}</p>
        <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
      </Ecran>
    )
  }
  if (!setari.data || !nom.data) {
    return (
      <Ecran>
        <div className="grid gap-6 lg:grid-cols-[14rem_minmax(0,1fr)]" aria-busy="true" aria-label="Se încarcă">
          <Skeleton className="h-96" />
          <Skeleton className="h-96" />
        </div>
      </Ecran>
    )
  }

  const s = setari.data
  const luna = numeLuna(s.luna)
  const grupa = aleasa === PARAMETRI ? null : (s.grupe.find((g) => cheie(g.titlu) === aleasa) ?? s.grupe[0])
  const ctx = { nom: nom.data, bazeCalcul: s.bazeCalcul }

  const alege = (c: string) => {
    setDeschis(null)
    setParametri({ grupa: c }, { replace: true })
  }
  const legatura = (c: string, titlu: string, activ: boolean) => (
    <li key={c}>
      <button
        type="button"
        aria-current={activ ? 'page' : undefined}
        onClick={() => alege(c)}
        className={cn(
          'w-full rounded-md px-3 py-1.5 text-left text-sm transition-colors outline-none hover:bg-muted focus-visible:ring-3 focus-visible:ring-ring/50',
          activ && 'bg-secondary font-medium',
        )}
      >
        {titlu}
      </button>
    </li>
  )

  return (
    <Ecran>
      <div className="grid gap-6 lg:grid-cols-[14rem_minmax(0,1fr)]">
        <nav aria-label="Grupele de setări" className="space-y-4">
          <div className="space-y-1">
            <p className="px-3 text-sm text-muted-foreground">Ale spitalului</p>
            <ul className="space-y-0.5">{s.grupe.map((g) => legatura(cheie(g.titlu), g.titlu, g === grupa))}</ul>
          </div>
          <div className="space-y-1">
            <p className="px-3 text-sm text-muted-foreground">Din lege</p>
            <ul className="space-y-0.5">{legatura(PARAMETRI, 'Parametri legali', grupa === null)}</ul>
          </div>
        </nav>

        {grupa ? (
          <section aria-labelledby="titlu-grupa" className="min-w-0 space-y-3">
            <header className="space-y-1">
              <h2 id="titlu-grupa" className="text-2xl">{grupa.titlu}</h2>
              <p className="max-w-prose text-sm text-muted-foreground">
                Valorile pentru {luna}. O schimbare se aplică din {luna} înainte; lunile închise rămân cu valorile de atunci.
              </p>
            </header>
            <ul key={cheie(grupa.titlu)}>
              {grupa.setari.map((x) => (
                <SetareRand
                  key={x.cod}
                  s={x}
                  ctx={ctx}
                  poateModifica={scrie}
                  deschis={deschis === x.cod}
                  deschide={deschis === null ? () => setDeschis(x.cod) : undefined}
                  inchide={() => setDeschis(null)}
                />
              ))}
            </ul>
          </section>
        ) : (
          <section aria-labelledby="titlu-grupa" className="min-w-0 space-y-4">
            <header className="space-y-1">
              <h2 id="titlu-grupa" className="text-2xl">Parametri legali</h2>
              <p className="max-w-prose text-sm text-muted-foreground">
                Valorile din lege folosite la calculul lunii {luna}. Se actualizează pentru toate spitalele odată cu programul sau de administratorul programului, cu data de la care se aplică.
                {esteAdministratorSpital(eu) && ' Dacă legea s-a schimbat și actualizarea nu a sosit încă, puteți adăuga singur valoarea nouă.'}
              </p>
            </header>
            {legali.error ? (
              <p className="text-destructive">{legali.error.message}</p>
            ) : !legali.data ? (
              <Skeleton className="h-96" aria-busy="true" aria-label="Se încarcă" />
            ) : (
              <ParametriLegali p={legali.data} poateAdauga={esteAdministratorSpital(eu)} />
            )}
          </section>
        )}
      </div>
    </Ecran>
  )
}

function Ecran({ children }: { children: ReactNode }) {
  return (
    <div className="mx-auto max-w-7xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl">Setări</h1>
        <p className="text-muted-foreground">Cum calculează programul salariile la acest spital.</p>
      </header>
      {children}
    </div>
  )
}
