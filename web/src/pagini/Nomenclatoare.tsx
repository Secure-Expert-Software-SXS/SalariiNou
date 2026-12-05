import type { ReactNode } from 'react'
import { useSearchParams } from 'react-router'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { type Element, type Nomenclatoare as Nom, useNomenclatoare } from '@/lib/angajati'
import { poateScrie, useEu } from '@/lib/sesiune'
import { cn } from '@/lib/utils'
import { Banci, Functii, LocuriMunca, Sindicate, Sporuri, TipuriPrima, TipuriRetinere } from './nomenclatoare/Liste'

interface Lista {
  cheie: string
  titlu: string
  despre: string
  numar: (n: Nom) => number
  continut: (n: Nom, scrie: boolean) => ReactNode
}

// Listele pe care le completează spitalul.
const aleSpitalului: Lista[] = [
  { cheie: 'functii', titlu: 'Funcții', despre: 'Funcțiile din încadrare; categoria OUG 63/2023 hotărăște sumele din ordonanță.', numar: (n) => n.functii.length, continut: (n, s) => <Functii nom={n} poateModifica={s} /> },
  { cheie: 'locuri-munca', titlu: 'Locuri de muncă', despre: 'Secțiile și compartimentele; statul de plată se grupează pe ele, în ordinea dată.', numar: (n) => n.locuriMunca.length, continut: (n, s) => <LocuriMunca nom={n} poateModifica={s} /> },
  { cheie: 'sporuri', titlu: 'Sporuri', despre: 'Sporurile care se acordă angajaților (în fișa fiecăruia). Sporul de vechime se calculează singur.', numar: (n) => n.sporuri.length, continut: (n, s) => <Sporuri nom={n} poateModifica={s} /> },
  { cheie: 'tipuri-retinere', titlu: 'Tipuri de rețineri', despre: 'Ratele, popririle, chiriile și celelalte rețineri din luna de lucru. Sindicatul are lista lui.', numar: (n) => n.tipuriRetinere.length, continut: (n, s) => <TipuriRetinere nom={n} poateModifica={s} /> },
  { cheie: 'sindicate', titlu: 'Sindicate', despre: 'Cotizația se reține singură, în fiecare lună, la membrii sindicatului (din fișa angajatului).', numar: (n) => n.sindicate.length, continut: (n, s) => <Sindicate nom={n} poateModifica={s} /> },
  { cheie: 'banci', titlu: 'Bănci', despre: 'Băncile la care angajații au cont pentru salariu.', numar: (n) => n.banci.length, continut: (n, s) => <Banci nom={n} poateModifica={s} /> },
  { cheie: 'tipuri-prima', titlu: 'Tipuri de prime', despre: 'Felurile de prime din luna de lucru. Suma scrisă la angajat e brută.', numar: (n) => n.tipuriPrima.length, continut: (n, s) => <TipuriPrima nom={n} poateModifica={s} /> },
]

// Listele naționale: vin din șablon și se schimbă doar odată cu legea.
const nationale: Lista[] = [
  { cheie: 'tipuri-concediu', titlu: 'Tipuri de concedii', despre: '', numar: (n) => n.tipuriConcediu.length, continut: (n) => <ListaSimpla randuri={n.tipuriConcediu} /> },
  { cheie: 'tipuri-concediu-medical', titlu: 'Concedii medicale', despre: '', numar: (n) => n.tipuriConcediuMedical.length, continut: (n) => <ListaSimpla randuri={n.tipuriConcediuMedical} /> },
  { cheie: 'tipuri-garda', titlu: 'Tipuri de gărzi', despre: '', numar: (n) => n.tipuriGarda.length, continut: (n) => <ListaSimpla randuri={n.tipuriGarda} /> },
  { cheie: 'regimuri-lucru', titlu: 'Regimuri de lucru', despre: '', numar: (n) => n.regimuriLucru.length, continut: (n) => <ListaSimpla randuri={n.regimuriLucru} /> },
  { cheie: 'grade', titlu: 'Grade', despre: '', numar: (n) => n.grade.length, continut: (n) => <ListaSimpla randuri={n.grade} /> },
  { cheie: 'gradatii', titlu: 'Gradații', despre: '', numar: (n) => n.gradatii.length, continut: (n) => <ListaSimpla randuri={n.gradatii} /> },
  { cheie: 'grade-handicap', titlu: 'Grade de handicap', despre: '', numar: (n) => n.gradeHandicap.length, continut: (n) => <ListaSimpla randuri={n.gradeHandicap} /> },
]
const despreNationale = 'Listă națională, din șablonul legal; se schimbă odată cu legea, nu din acest ecran.'

/** Nomenclatoarele spitalului: în stânga listele, în dreapta lista aleasă (stă în adresă: ?lista=sporuri). */
export function Nomenclatoare() {
  const nom = useNomenclatoare()
  const scrie = poateScrie(useEu().data)
  const [parametri, setParametri] = useSearchParams()
  const toate = [...aleSpitalului, ...nationale]
  const aleasa = toate.find((l) => l.cheie === parametri.get('lista')) ?? aleSpitalului[0]
  const eNationala = nationale.includes(aleasa)

  if (nom.error) {
    return (
      <Ecran>
        <p className="text-destructive">{nom.error.message}</p>
        <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
      </Ecran>
    )
  }
  if (!nom.data) {
    return (
      <Ecran>
        <div className="grid gap-6 lg:grid-cols-[14rem_minmax(0,1fr)]" aria-busy="true" aria-label="Se încarcă">
          <Skeleton className="h-96" />
          <Skeleton className="h-96" />
        </div>
      </Ecran>
    )
  }
  const n = nom.data

  const legatura = (l: Lista) => (
    <li key={l.cheie}>
      <button
        type="button"
        aria-current={l === aleasa ? 'page' : undefined}
        onClick={() => setParametri({ lista: l.cheie }, { replace: true })}
        className={cn(
          'flex w-full items-baseline justify-between gap-2 rounded-md px-3 py-1.5 text-left text-sm transition-colors outline-none hover:bg-muted focus-visible:ring-3 focus-visible:ring-ring/50',
          l === aleasa && 'bg-secondary font-medium',
        )}
      >
        {l.titlu}
        <span className="cifre text-xs text-muted-foreground">{l.numar(n)}</span>
      </button>
    </li>
  )

  return (
    <Ecran>
      <div className="grid gap-6 lg:grid-cols-[14rem_minmax(0,1fr)]">
        <nav aria-label="Listele" className="space-y-4">
          <div className="space-y-1">
            <p className="px-3 text-sm text-muted-foreground">Ale spitalului</p>
            <ul className="space-y-0.5">{aleSpitalului.map(legatura)}</ul>
          </div>
          <div className="space-y-1">
            <p className="px-3 text-sm text-muted-foreground">Naționale (doar de citit)</p>
            <ul className="space-y-0.5">{nationale.map(legatura)}</ul>
          </div>
        </nav>
        <section aria-labelledby="titlu-lista" className="min-w-0 space-y-4">
          <header className="space-y-1">
            <h2 id="titlu-lista" className="text-2xl">{aleasa.titlu}</h2>
            <p className="max-w-prose text-sm text-muted-foreground">{eNationala ? despreNationale : aleasa.despre}</p>
            {!eNationala && (
              <p className="max-w-prose text-sm text-muted-foreground">
                Rândurile nu se șterg, pentru că pot fi folosite de angajați și de lunile trecute; ce nu se mai folosește se poate redenumi.
              </p>
            )}
          </header>
          {/* Cheia închide formularele deschise la schimbarea listei. */}
          <div key={aleasa.cheie}>{aleasa.continut(n, scrie && !eNationala)}</div>
        </section>
      </div>
    </Ecran>
  )
}

function ListaSimpla({ randuri }: { randuri: Element[] }) {
  return (
    <Table>
      <TableHeader>
        <TableRow>
          <TableHead>Denumirea</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {randuri.map((r) => (
          <TableRow key={r.id}>
            <TableCell>{r.denumire}</TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  )
}

function Ecran({ children }: { children: ReactNode }) {
  return (
    <div className="mx-auto max-w-7xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl">Nomenclatoare</h1>
        <p className="text-muted-foreground">Listele din care se aleg datele angajaților și ale lunii.</p>
      </header>
      {children}
    </div>
  )
}
