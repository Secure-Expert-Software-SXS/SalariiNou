import { useQueryClient } from '@tanstack/react-query'
import { Download } from 'lucide-react'
import { type ReactNode, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { CertificateD112 } from '@/pagini/declaratii/CertificateD112'
import { Alegere, Camp } from '@/components/formular'
import { Button, buttonVariants } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import type { ProblemaLuna } from '@/lib/calcul'
import { adresaFisierD112, type DeclaratieD112, type FelD112, poateDescarcaDeclaratii, TipuriD112, useD112 } from '@/lib/d112'
import { formatDataOra, formatLei, numeLuna } from '@/lib/format'
import { poateScrie, useEu } from '@/lib/sesiune'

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
  // Felul declarației: fără alegere, serverul propune rectificativa dacă luna are deja o D112 descărcată.
  const [fel, setFel] = useState<FelD112>({})
  const d112 = useD112(luna, fel)
  const eu = useEu().data
  const descarca = poateDescarcaDeclaratii(eu)
  const qc = useQueryClient()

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

  const alegeLuna = (valoare: string) => {
    setFel({})
    setParametri({ luna: valoare.slice(0, 7) }, { replace: true })
  }
  const nr = d.probleme.length
  const textButon = d.rectificativa ? 'Descarcă rectificativa D112' : 'Descarcă fișierul D112'
  // Descărcarea se ține minte pe server: lista descărcărilor se reîncarcă, iar felul ales rămâne pe ecran.
  const dupaDescarcare = () => {
    setFel({ rectificativa: d.rectificativa, tip: d.tipRec })
    setTimeout(() => void qc.invalidateQueries({ queryKey: ['d112'] }), 1500)
  }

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
        <Camp id="fel" eticheta="Declarația">
          <Alegere id="fel" className="w-48" value={d.rectificativa ? 'r' : 'i'}
            onChange={(e) => setFel({ rectificativa: e.target.value === 'r', tip: null })}>
            <option value="i">Inițială</option>
            <option value="r">Rectificativă</option>
          </Alegere>
        </Camp>
        {d.rectificativa && (
          <Camp id="motiv" eticheta="Motivul rectificativei">
            <Alegere id="motiv" className="w-96 max-w-full" value={d.tipRec ?? ''}
              onChange={(e) => setFel({ rectificativa: true, tip: e.target.value ? Number(e.target.value) : null })}>
              {d.motiveRectificativa.map((m) => (
                <option key={m.cod ?? 0} value={m.cod ?? ''}>{m.denumire}</option>
              ))}
            </Alegere>
          </Camp>
        )}
        {d.dataCalcul && (
          <p className="pb-2 text-sm text-muted-foreground">
            Din calculul făcut pe <span className="cifre">{formatDataOra(d.dataCalcul)}</span>.
          </p>
        )}
      </div>

      {d.rectificativa && <DespreRectificativa d={d} />}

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
              <a href={adresaFisierD112(d.luna, { rectificativa: d.rectificativa, tip: d.tipRec })} download={d.numeFisier}
                className={buttonVariants({ className: 'h-10 px-5' })} onClick={dupaDescarcare}>
                <Download />
                {textButon}
              </a>
            ) : (
              <Button className="h-10 px-5" disabled>
                <Download />
                {textButon}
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

      {d.descarcari.length > 0 && <Descarcari d={d} />}

      <CertificateD112 luna={d.luna} poateModifica={poateScrie(eu)} />
    </Ecran>
  )
}

const denumiriFel: Record<string, string> = {
  Adaugat: 'Adăugat',
  Scos: 'Scos',
  CnpCorectat: 'CNP corectat',
  NumeCorectat: 'Nume corectat',
  DateSchimbate: 'Date schimbate',
}

/** Ce face rectificativa și ce schimbă față de ultima declarație descărcată din program. */
function DespreRectificativa({ d }: { d: DeclaratieD112 }) {
  return (
    <section aria-labelledby="rectificativa" className="max-w-3xl space-y-3">
      <h2 id="rectificativa" className="text-xl">
        {d.comparatCu ? `Ce se schimbă față de declarația din ${formatDataOra(d.comparatCu.data)}` : 'Rectificativa'}
      </h2>
      <p className="text-sm text-muted-foreground">
        Rectificativa înlocuiește toată declarația lunii: cuprinde toți angajații, cu datele corectate în fișă și la
        certificatele medicale de mai jos. Sumele sunt cele plătite în lună; o sumă plătită greșit se corectează în luna de
        lucru, la „Alte sume”. ANAF nu primește în aceeași zi declarația inițială și rectificativa pentru aceeași lună.
      </p>
      {!d.comparatCu ? (
        <p>
          Programul nu are declarația depusă pentru această lună (a fost făcută în alt program), deci nu poate arăta ce se
          schimbă. Verificați datele înainte de depunere.
        </p>
      ) : d.schimbari.length === 0 && d.diferenteObligatii.length === 0 ? (
        <p>Nimic nu s-a schimbat față de declarația descărcată atunci.</p>
      ) : (
        <>
          {d.schimbari.length > 0 && (
            <Table containerClassName="rounded-lg border" aria-label="Persoanele cu date schimbate">
              <TableHeader>
                <TableRow className="hover:bg-transparent">
                  <TableHead className="w-20">Marca</TableHead>
                  <TableHead>Nume</TableHead>
                  <TableHead>Schimbarea</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {d.schimbari.map((s) => (
                  <TableRow key={`${s.marca}-${s.fel}`}>
                    <TableCell className="cifre">{s.marca}</TableCell>
                    <TableCell>{s.nume}</TableCell>
                    <TableCell className="whitespace-normal">
                      <span className="font-medium">{denumiriFel[s.fel] ?? s.fel}</span>: {s.mesaj}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
          {d.diferenteObligatii.length > 0 && (
            <Table containerClassName="rounded-lg border" aria-label="Obligațiile de plată schimbate">
              <TableHeader>
                <TableRow className="hover:bg-transparent">
                  <TableHead className="w-16">Cod</TableHead>
                  <TableHead>Obligația de plată</TableHead>
                  <TableHead className="text-right">Declarat înainte</TableHead>
                  <TableHead className="text-right">Acum</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {d.diferenteObligatii.map((o) => (
                  <TableRow key={o.cod}>
                    <TableCell className="cifre">{o.cod}</TableCell>
                    <TableCell className="whitespace-normal">{o.denumire}</TableCell>
                    <TableCell className="cifre text-right">{formatLei(o.inainte)}</TableCell>
                    <TableCell className="cifre text-right">{formatLei(o.acum)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
        </>
      )}
    </section>
  )
}

/** D112 descărcate din program pentru lună, cea mai nouă prima. */
function Descarcari({ d }: { d: DeclaratieD112 }) {
  const motiv = (tip: number | null) => d.motiveRectificativa.find((m) => m.cod === tip)?.denumire
  return (
    <section aria-labelledby="descarcari" className="max-w-3xl space-y-3 border-t pt-6">
      <h2 id="descarcari" className="text-xl">Declarații descărcate pentru această lună</h2>
      <Table containerClassName="rounded-lg border" aria-label="Declarațiile descărcate">
        <TableHeader>
          <TableRow className="hover:bg-transparent">
            <TableHead>Data</TableHead>
            <TableHead>Felul</TableHead>
            <TableHead>Cine</TableHead>
            <TableHead className="text-right">Total de plată</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {d.descarcari.map((x) => (
            <TableRow key={x.data}>
              <TableCell className="cifre">{formatDataOra(x.data)}</TableCell>
              <TableCell className="whitespace-normal">
                {x.rectificativa ? `Rectificativă${x.tipRec ? ` (${motiv(x.tipRec)?.toLowerCase()})` : ''}` : 'Inițială'}
              </TableCell>
              <TableCell>{x.utilizator}</TableCell>
              <TableCell className="cifre text-right">{formatLei(x.totalPlata)} lei</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </section>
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
      <dd className="font-heading text-2xl">{valoare}</dd>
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
