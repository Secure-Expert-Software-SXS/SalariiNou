import { Download } from 'lucide-react'
import type { ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Alegere, Camp } from '@/components/formular'
import { Button, buttonVariants } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import type { ProblemaLuna } from '@/lib/calcul'
import { poateDescarcaDeclaratii } from '@/lib/d112'
import { adresaFisierD100, useD100, type FondHandicap } from '@/lib/d100'
import { formatLei, formatNumar, numeLuna } from '@/lib/format'
import { useEu } from '@/lib/sesiune'

/** Grupa de setări cu datele spitalului pentru declarații și cea cu parametrii legali (cheile din adresa ecranului Setări). */
const SETARI_DECLARATII = '/setari?grupa=datele-spitalului-pentru-declaratii'
const SETARI_PARAMETRI = '/setari?grupa=parametri-legali'

const legatura = 'font-medium text-primary underline-offset-4 hover:underline'

/**
 * Declarația D100 a unei luni calculate: vărsământul spitalului pentru persoanele cu handicap neîncadrate (Legea 448/2006,
 * art. 78), cu socoteala lui și fișierul pentru ANAF. Luna stă în adresă (?luna=2026-09).
 */
export function D100() {
  const [parametri, setParametri] = useSearchParams()
  const aleasa = parametri.get('luna')
  const luna = aleasa && /^\d{4}-\d{2}$/.test(aleasa) ? `${aleasa}-01` : undefined
  const d100 = useD100(luna)
  const descarca = poateDescarcaDeclaratii(useEu().data)

  if (d100.error) {
    return (
      <Ecran>
        <p className="text-destructive">{d100.error.message}</p>
        {luna ? (
          <Link to="/declaratii/d100" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Ultima lună calculată</Link>
        ) : (
          <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
        )}
      </Ecran>
    )
  }
  if (!d100.data) {
    return (
      <Ecran>
        <div className="space-y-4" aria-busy="true" aria-label="Se pregătește declarația">
          <Skeleton className="h-10 w-72" />
          <Skeleton className="h-48 max-w-3xl" />
        </div>
      </Ecran>
    )
  }

  const d = d100.data
  if (!d.luna) {
    return (
      <Ecran>
        <p className="text-muted-foreground">
          Declarația D100 se face pentru o lună calculată. Nicio lună nu e calculată încă în acest program.
        </p>
        <Link to="/calcul" className={buttonVariants({ className: 'h-9' })}>Calculul lunii</Link>
      </Ecran>
    )
  }

  const alegeLuna = (valoare: string) => setParametri({ luna: valoare.slice(0, 7) }, { replace: true })
  const nr = d.probleme.length
  const dePlata = (d.fond?.suma ?? 0) > 0

  return (
    <Ecran subtitlu={numeLuna(d.luna)}>
      <Camp id="luna" eticheta="Luna">
        <Alegere id="luna" className="w-48" value={d.luna} onChange={(e) => alegeLuna(e.target.value)}>
          {d.luniCalculate.map((l) => (
            <option key={l} value={l}>{numeLuna(l)}</option>
          ))}
        </Alegere>
      </Camp>

      <section aria-labelledby="fisier" className="max-w-3xl space-y-3">
        <h2 id="fisier" className="sr-only">Fișierul pentru ANAF</h2>
        {nr > 0 ? (
          <p className="font-medium text-destructive">
            Declarația are {nr === 1 ? 'o greșeală' : `${nr} greșeli`}; fișierul se poate descărca după ce le reparați.
          </p>
        ) : dePlata ? (
          <p>Declarația e completă și a trecut verificările ANAF.</p>
        ) : (
          <p>În această lună spitalul nu datorează vărsământul, deci nu e nimic de declarat în D100.</p>
        )}
        {dePlata && (
          <div className="flex flex-wrap items-center gap-3">
            {descarca ? (
              d.sePoateDescarca ? (
                <a href={adresaFisierD100(d.luna)} download={d.numeFisier} className={buttonVariants({ className: 'h-10 px-5' })}>
                  <Download />
                  Descarcă fișierul D100
                </a>
              ) : (
                <Button className="h-10 px-5" disabled>
                  <Download />
                  Descarcă fișierul D100
                </Button>
              )
            ) : (
              <p className="text-sm text-muted-foreground">Fișierul îl descarcă salarizarea sau contabilitatea.</p>
            )}
            {d.sePoateDescarca && descarca && <span className="cifre text-sm text-muted-foreground">{d.numeFisier}</span>}
          </div>
        )}
        {d.sePoateDescarca && descarca && (
          <p className="text-sm text-muted-foreground">
            Fișierul se deschide cu programul de validare de la ANAF (DUKIntegrator), se semnează și se depune pe e-guvernare.ro.
            Suma se plătește până pe <span className="cifre">{d.scadenta}</span>, cu numărul de evidență{' '}
            <span className="cifre">{d.numarEvidenta}</span>.
          </p>
        )}
      </section>

      {nr > 0 && <Probleme probleme={d.probleme} />}

      {d.fond && <Socoteala fond={d.fond} luna={d.luna} />}

      <section aria-labelledby="spital" className="max-w-3xl space-y-3 border-t pt-6">
        <div className="flex flex-wrap items-baseline justify-between gap-2">
          <h2 id="spital" className="text-xl">Datele spitalului</h2>
          <Link to={SETARI_DECLARATII} className={`text-sm ${legatura}`}>Modifică în Setări</Link>
        </div>
        <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
          <Rand eticheta="Denumirea" valoare={d.denumire} />
          <Rand eticheta="CUI" valoare={d.cui} cifre />
          <Rand eticheta="Adresa" valoare={d.adresa} />
          <Rand eticheta="Semnează" valoare={[d.declarant, d.functieDeclarant].filter(Boolean).join(', ')} />
        </dl>
      </section>
    </Ecran>
  )
}

/** Socoteala vărsământului pe hârtie: numărul mediu, locurile obligatorii, cele neocupate și suma. */
function Socoteala({ fond: f, luna }: { fond: FondHandicap; luna: string }) {
  return (
    <section aria-labelledby="socoteala" className="max-w-3xl space-y-4 border-t pt-6">
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <h2 id="socoteala" className="text-xl">Socoteala lunii</h2>
        <Link to={`/liste?lista=fond-handicap&luna=${luna.slice(0, 7)}`} className={`text-sm ${legatura}`}>Lista pe angajați</Link>
      </div>
      <dl className="grid gap-6 sm:grid-cols-3">
        <Cifra eticheta="Numărul mediu de angajați" valoare={formatNumar(f.numarMediuAngajati)} />
        <Cifra eticheta="Dintre care cu handicap" valoare={formatNumar(f.numarMediuCuHandicap)} />
        <Cifra eticheta="Vărsământul lunii" valoare={`${formatLei(f.suma)} lei`} />
      </dl>
      {f.subPrag ? (
        <p className="text-muted-foreground">
          Spitalul are sub {formatNumar(f.pragAngajati)} de angajați (numărul mediu), deci legea nu îi cere să angajeze persoane cu
          handicap și nu plătește vărsământul.
        </p>
      ) : (
        <p className="text-muted-foreground">
          {formatNumar(f.procentAngajati)}% din <span className="cifre">{formatNumar(f.numarMediuAngajati)}</span> înseamnă{' '}
          <span className="cifre">{formatNumar(f.locuriObligatorii)}</span> locuri pentru persoane cu handicap; sunt ocupate{' '}
          <span className="cifre">{formatNumar(f.numarMediuCuHandicap)}</span>, deci rămân{' '}
          <span className="cifre">{formatNumar(f.locuriNeocupate)}</span>. Fiecare loc neocupat se plătește cu salariul minim
          (<span className="cifre">{formatLei(f.salariuMinim)}</span> lei): <span className="cifre">{formatLei(f.suma)}</span> lei.
        </p>
      )}
    </section>
  )
}

/** Ce oprește declarația, cu locul unde se repară (Setări). */
function Probleme({ probleme }: { probleme: ProblemaLuna[] }) {
  return (
    <section aria-labelledby="probleme" className="max-w-3xl space-y-2">
      <h2 id="probleme" className="text-xl">De reparat</h2>
      <ul className="list-disc space-y-1.5 pl-5">
        {probleme.map((p, i) => (
          <li key={i}>
            {p.mesaj}{' '}
            {p.mesaj.includes('Parametri legali') ? (
              <Link to={SETARI_PARAMETRI} className={legatura}>Parametri legali</Link>
            ) : (
              p.mesaj.includes('Setări') && <Link to={SETARI_DECLARATII} className={legatura}>Setări</Link>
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
        <h1 className="text-3xl">Declarația D100</h1>
        <p className="text-muted-foreground">
          Vărsământul pentru persoanele cu handicap neîncadrate{subtitlu && <>, <span>{subtitlu}</span></>}
        </p>
      </header>
      {children}
    </div>
  )
}
