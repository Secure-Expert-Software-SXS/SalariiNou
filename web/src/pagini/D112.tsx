import { Download } from 'lucide-react'
import type { ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Alegere, Camp } from '@/components/formular'
import { Button, buttonVariants } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import type { ProblemaLuna } from '@/lib/calcul'
import { adresaFisierD112, poateDescarcaDeclaratii, TipuriD112, useD112 } from '@/lib/d112'
import { formatDataOra, formatLei, numeLuna } from '@/lib/format'
import { useEu } from '@/lib/sesiune'

/** Grupa de setări cu datele spitalului pentru declarații (cheia din adresa ecranului Setări). */
const SETARI_DECLARATII = '/setari?grupa=datele-spitalului-pentru-declaratii'

const legatura = 'font-medium text-primary underline-offset-4 hover:underline'

/**
 * Declarația D112 a unei luni calculate: datele spitalului, ce se declară, sumele de plată și fișierul pentru ANAF.
 * Fișierul se descarcă doar când nu e nicio problemă (ANAF l-ar respinge). Luna stă în adresă (?luna=2026-09).
 */
export function D112() {
  const [parametri, setParametri] = useSearchParams()
  const aleasa = parametri.get('luna')
  const luna = aleasa && /^\d{4}-\d{2}$/.test(aleasa) ? `${aleasa}-01` : undefined
  const d112 = useD112(luna)
  const descarca = poateDescarcaDeclaratii(useEu().data)

  if (d112.error) {
    return (
      <Ecran>
        <p className="text-destructive">{d112.error.message}</p>
        {luna ? (
          <Link to="/declaratii/d112" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Ultima lună calculată</Link>
        ) : (
          <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
        )}
      </Ecran>
    )
  }
  if (!d112.data) {
    return (
      <Ecran>
        <div className="space-y-4" aria-busy="true" aria-label="Se pregătește declarația">
          <Skeleton className="h-10 w-72" />
          <Skeleton className="h-32 max-w-3xl" />
          <Skeleton className="h-64 max-w-3xl" />
        </div>
      </Ecran>
    )
  }

  const d = d112.data
  if (!d.luna) {
    return (
      <Ecran>
        <p className="text-muted-foreground">
          Declarația D112 se face pentru o lună calculată. Nicio lună nu e calculată încă în acest program.
        </p>
        <Link to="/calcul" className={buttonVariants({ className: 'h-9' })}>Calculul lunii</Link>
      </Ecran>
    )
  }

  const alegeLuna = (valoare: string) => setParametri({ luna: valoare.slice(0, 7) }, { replace: true })
  const nr = d.probleme.length

  return (
    <Ecran subtitlu={numeLuna(d.luna)}>
      <div className="flex flex-wrap items-end gap-4">
        <Camp id="luna" eticheta="Luna">
          <Alegere id="luna" className="w-48" value={d.luna} onChange={(e) => alegeLuna(e.target.value)}>
            {d.luniCalculate.map((l) => (
              <option key={l} value={l}>{numeLuna(l)}</option>
            ))}
          </Alegere>
        </Camp>
        {d.dataCalcul && (
          <p className="pb-2 text-sm text-muted-foreground">
            Din calculul făcut pe <span className="cifre">{formatDataOra(d.dataCalcul)}</span>.
          </p>
        )}
      </div>

      <section aria-labelledby="fisier" className="max-w-3xl space-y-3">
        <h2 id="fisier" className="sr-only">Fișierul pentru ANAF</h2>
        {nr > 0 ? (
          <p className="font-medium text-destructive">
            Declarația are {nr === 1 ? 'o greșeală' : `${nr} greșeli`}; fișierul se poate descărca după ce le reparați.
          </p>
        ) : (
          <p>Declarația e completă și a trecut verificările ANAF.</p>
        )}
        <div className="flex flex-wrap items-center gap-3">
          {descarca ? (
            d.sePoateDescarca ? (
              <a href={adresaFisierD112(d.luna)} download={d.numeFisier} className={buttonVariants({ className: 'h-10 px-5' })}>
                <Download />
                Descarcă fișierul D112
              </a>
            ) : (
              <Button className="h-10 px-5" disabled>
                <Download />
                Descarcă fișierul D112
              </Button>
            )
          ) : (
            <p className="text-sm text-muted-foreground">Fișierul îl descarcă salarizarea sau contabilitatea.</p>
          )}
          {d.sePoateDescarca && descarca && <span className="cifre text-sm text-muted-foreground">{d.numeFisier}</span>}
        </div>
        {d.sePoateDescarca && descarca && (
          <p className="text-sm text-muted-foreground">
            Fișierul se deschide cu programul de validare de la ANAF (DUKIntegrator), se semnează și se depune pe e-guvernare.ro.
          </p>
        )}
      </section>

      {nr > 0 && <Probleme probleme={d.probleme} />}

      {d.spital && (
        <section aria-labelledby="spital" className="max-w-3xl space-y-3 border-t pt-6">
          <div className="flex flex-wrap items-baseline justify-between gap-2">
            <h2 id="spital" className="text-xl">Datele spitalului</h2>
            <Link to={SETARI_DECLARATII} className={`text-sm ${legatura}`}>Modifică în Setări</Link>
          </div>
          <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
            <Rand eticheta="Denumirea" valoare={d.spital.denumire} />
            <Rand eticheta="CUI" valoare={d.spital.cui} cifre />
            <Rand eticheta="Codul CAEN" valoare={d.spital.codCaen} cifre />
            <Rand eticheta="Casa de sănătate" valoare={d.spital.casaSanatate} />
            <Rand eticheta="Adresa" valoare={d.spital.adresa} />
            <Rand eticheta="Semnează" valoare={[d.spital.declarant, d.spital.functieDeclarant].filter(Boolean).join(', ')} />
          </dl>
        </section>
      )}

      {d.spital && (
        <section aria-labelledby="sume" className="max-w-3xl space-y-4 border-t pt-6">
          <h2 id="sume" className="text-xl">Ce se declară</h2>
          <dl className="grid gap-6 sm:grid-cols-3">
            <Cifra eticheta="Persoane declarate" valoare={String(d.asigurati)} />
            <Cifra eticheta="Salariați" valoare={String(d.salariati)} />
            <Cifra eticheta="Fondul de salarii" valoare={`${formatLei(d.fondSalarii)} lei`} />
          </dl>
          <Table containerClassName="rounded-lg border" aria-label="Obligațiile de plată">
            <TableHeader>
              <TableRow className="hover:bg-transparent">
                <TableHead className="w-16">Cod</TableHead>
                <TableHead>Obligația de plată</TableHead>
                <TableHead className="text-right">Datorat</TableHead>
                <TableHead className="text-right">De plată</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {d.obligatii.map((o) => (
                <TableRow key={o.cod}>
                  <TableCell className="cifre">{o.cod}</TableCell>
                  <TableCell className="whitespace-normal">{o.denumire}</TableCell>
                  <TableCell className="cifre text-right">{formatLei(o.datorat)}</TableCell>
                  <TableCell className="cifre text-right">{formatLei(o.dePlata)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
            <TableFooter>
              <TableRow>
                <TableCell colSpan={3} className="font-semibold">Total de plată</TableCell>
                <TableCell className="cifre text-right font-semibold">{formatLei(d.totalPlata)} lei</TableCell>
              </TableRow>
            </TableFooter>
          </Table>
        </section>
      )}
    </Ecran>
  )
}

/** Ce oprește declarația, cu locul unde se repară: Setări (datele spitalului), calculul lunii sau fișa angajatului. */
function Probleme({ probleme }: { probleme: ProblemaLuna[] }) {
  return (
    <section aria-labelledby="probleme" className="max-w-3xl space-y-2">
      <h2 id="probleme" className="text-xl">De reparat</h2>
      <ul className="list-disc space-y-1.5 pl-5">
        {probleme.map((p, i) => (
          <li key={`${p.marca}-${i}`}>
            <span className="font-medium">{p.marca === 0 ? (p.nume || 'Spitalul') : `Marca ${p.marca}, ${p.nume}`}</span>: {p.mesaj}{' '}
            {p.tip === TipuriD112.CalculVechi ? (
              <Link to="/calcul" className={legatura}>Calculul lunii</Link>
            ) : p.marca === 0 ? (
              p.mesaj.includes('Setări') && <Link to={SETARI_DECLARATII} className={legatura}>Setări</Link>
            ) : (
              <Link to={`/angajati/${p.marca}`} className={legatura}>Fișa angajatului</Link>
            )}
          </li>
        ))}
      </ul>
    </section>
  )
}

function Rand({ eticheta, valoare, cifre }: { eticheta: string; valoare: string; cifre?: boolean }) {
  return (
    <div className="space-y-0.5">
      <dt className="text-sm text-muted-foreground">{eticheta}</dt>
      <dd className={cifre ? 'cifre' : undefined}>{valoare || <span className="text-muted-foreground">necompletat</span>}</dd>
    </div>
  )
}

function Cifra({ eticheta, valoare }: { eticheta: string; valoare: string }) {
  return (
    <div className="space-y-1 border-t pt-3">
      <dt className="text-sm text-muted-foreground">{eticheta}</dt>
      <dd className="cifre font-heading text-2xl">{valoare}</dd>
    </div>
  )
}

function Ecran({ subtitlu, children }: { subtitlu?: string; children: ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl">Declarația D112</h1>
        {subtitlu && <p className="text-muted-foreground first-letter:uppercase">{subtitlu}</p>}
      </header>
      {children}
    </div>
  )
}
