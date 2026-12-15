import { Download, Search } from 'lucide-react'
import { Fragment, type ReactNode, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Alegere, Camp } from '@/components/formular'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useLuna } from '@/lib/angajati'
import { descarca } from '@/lib/api'
import { filtruStat, type RandStat, schimbatDupaCalcul, useStatDePlata, useVerificareInchidere } from '@/lib/calcul'
import { formatDataOra, formatLei, normalizeaza, numeLuna } from '@/lib/format'
import { cn } from '@/lib/utils'
import { AlegereLuna } from '@/components/data'

type Vedere = 'toate' | 'venituri' | 'retineri'

interface Coloana {
  cheie: keyof RandStat
  antet: string
  /** În ce vedere apare; „mereu” = în toate (venitul brut și suma de plată). */
  in: Vedere | 'mereu'
}

// Ordinea din statul de plată: veniturile (care adunate dau venitul brut), apoi contribuțiile, reținerile și plata.
const coloane: Coloana[] = [
  { cheie: 'salariuTarifar', antet: 'Salariul de încadrare', in: 'venituri' },
  { cheie: 'zileLucrate', antet: 'Zile lucrate', in: 'venituri' },
  { cheie: 'salariuBaza', antet: 'Salariul de bază', in: 'venituri' },
  { cheie: 'sporVechime', antet: 'Spor de vechime', in: 'venituri' },
  { cheie: 'sporuri', antet: 'Alte sporuri', in: 'venituri' },
  { cheie: 'oreSuplimentare', antet: 'Ore suplimentare și de noapte', in: 'venituri' },
  { cheie: 'garzi', antet: 'Gărzi', in: 'venituri' },
  { cheie: 'indemnizatieConcediu', antet: 'Concediu de odihnă', in: 'venituri' },
  { cheie: 'concediiMedicale', antet: 'Concedii medicale', in: 'venituri' },
  { cheie: 'prime', antet: 'Prime', in: 'venituri' },
  { cheie: 'alteVenituri', antet: 'Alte venituri', in: 'venituri' },
  { cheie: 'venitBrut', antet: 'Venit brut', in: 'mereu' },
  { cheie: 'cas', antet: 'CAS', in: 'retineri' },
  { cheie: 'cass', antet: 'CASS', in: 'retineri' },
  { cheie: 'venitNet', antet: 'Venit net', in: 'retineri' },
  { cheie: 'deducerePersonala', antet: 'Deducere personală', in: 'retineri' },
  { cheie: 'bazaImpozit', antet: 'Baza de impozit', in: 'retineri' },
  { cheie: 'impozit', antet: 'Impozit', in: 'retineri' },
  { cheie: 'avans', antet: 'Avans', in: 'retineri' },
  { cheie: 'popriri', antet: 'Popriri', in: 'retineri' },
  { cheie: 'sindicat', antet: 'Sindicat', in: 'retineri' },
  { cheie: 'alteRetineri', antet: 'Alte rețineri', in: 'retineri' },
  { cheie: 'retineri', antet: 'Total rețineri', in: 'retineri' },
  { cheie: 'sumeAdaugate', antet: 'Sume adăugate la plată', in: 'retineri' },
  { cheie: 'dePlata', antet: 'De plată', in: 'mereu' },
  { cheie: 'card', antet: 'Pe card', in: 'retineri' },
  { cheie: 'restPlata', antet: 'Rest de plată', in: 'retineri' },
]

const vederi: [Vedere, string][] = [
  ['toate', 'Toate coloanele'],
  ['venituri', 'Venituri'],
  ['retineri', 'Contribuții și plată'],
]

/** Sumele rândurilor; zero rămâne gol, ca tabelul să se citească ușor (mai puțin la totaluri). */
function suma(r: RandStat, c: Coloana, total: boolean): string {
  const v = r[c.cheie] as number
  return v === 0 && !total ? '' : formatLei(v)
}

/**
 * Statul de plată al lunii, din rezultatele calculului: pe locuri de muncă, cu totalul fiecăruia și totalul general.
 * Luna stă în adresă (?luna=2026-09), ca să se poată vedea și statele lunilor trecute; la fel locul de muncă și sursa de
 * finanțare (?loc=…&sursa=…), care se aplică și statului tipărit și celui din Excel. Rândul se închide la vedere:
 * venit net − impozit − total rețineri + sume adăugate = de plată.
 */
export function StatPlata() {
  const stare = useLuna()
  const [parametri, setParametri] = useSearchParams()
  const lunaDeLucru = stare.data?.lunaDeLucru
  const aleasa = parametri.get('luna')
  const luna = aleasa && /^\d{4}-\d{2}$/.test(aleasa) ? `${aleasa}-01` : lunaDeLucru
  const loc = parametri.get('loc') ?? ''
  const sursa = parametri.get('sursa') ?? ''
  const stat = useStatDePlata(luna, loc, sursa)
  const eLunaDeLucru = luna === lunaDeLucru
  const inchidere = useVerificareInchidere(eLunaDeLucru && stare.data?.pornita === true)

  const [cauta, setCauta] = useState('')
  const [vedere, setVedere] = useState<Vedere>('toate')

  const eroare = stare.error ?? stat.error
  if (eroare) {
    return (
      <Ecran>
        <p className="text-destructive">{eroare.message}</p>
        <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
      </Ecran>
    )
  }
  if (!luna || !stat.data) {
    return (
      <Ecran>
        <div className="space-y-4" aria-busy="true" aria-label="Se încarcă">
          <Skeleton className="h-10 w-96" />
          <Skeleton className="h-96" />
        </div>
      </Ecran>
    )
  }

  const s = stat.data
  const grave = s.probleme.filter((p) => p.grava)
  const schimbat = eLunaDeLucru ? schimbatDupaCalcul(inchidere.data) : undefined
  const vizibile = coloane.filter((c) => vedere === 'toate' || c.in === 'mereu' || c.in === vedere)
  const text = normalizeaza(cauta.trim())
  const filtrat = text !== ''
  const grupe = s.grupe
    .map((g) => ({
      ...g,
      randuri: text === '' ? g.randuri : g.randuri.filter((r) => String(r.marca).startsWith(text) || normalizeaza(r.nume).includes(text)),
    }))
    .filter((g) => g.randuri.length > 0)
  const angajati = s.grupe.reduce((n, g) => n + g.randuri.length, 0)
  const gasiti = grupe.reduce((n, g) => n + g.randuri.length, 0)
  const nrColoane = vizibile.length + 2

  const alege = (cheie: 'luna' | 'loc' | 'sursa', valoare: string) => {
    const p = new URLSearchParams(parametri)
    if (valoare) p.set(cheie, valoare)
    else p.delete(cheie)
    setParametri(p, { replace: true })
  }
  const alegeLuna = (valoare: string) => alege('luna', valoare)

  return (
    <Ecran subtitlu={numeLuna(luna)}>
      <div className="flex flex-wrap items-end gap-4">
        <Camp id="luna" eticheta="Luna">
          <AlegereLuna id="luna" valoare={luna.slice(0, 7)} schimba={alegeLuna} />
        </Camp>
        {s.dataCalcul && (
          <p className="pb-2 text-sm text-muted-foreground">
            Calculat pe <span className="cifre">{formatDataOra(s.dataCalcul)}</span>.
          </p>
        )}
        {s.dataCalcul && <Documente luna={luna} loc={loc} sursa={sursa} />}
      </div>

      {!s.dataCalcul ? (
        <div className="space-y-3">
          <p className="text-muted-foreground">
            {eLunaDeLucru ? 'Luna de lucru nu a fost calculată încă.' : 'Pentru această lună nu există un calcul în program.'}
          </p>
          {eLunaDeLucru && <Link to="/calcul" className={buttonVariants({ className: 'h-9' })}>Calculul lunii</Link>}
        </div>
      ) : (
        <>
          {(schimbat || grave.length > 0) && (
            <Alert>
              <AlertDescription className="space-y-2">
                {schimbat && <p>{schimbat}</p>}
                {grave.length > 0 && (
                  <p>
                    {grave.length === 1
                      ? `Marca ${grave[0].marca} (${grave[0].nume}) nu a putut fi calculată și nu apare în stat.`
                      : `${grave.length} angajați nu au putut fi calculați și nu apar în stat.`}
                  </p>
                )}
                <Link to="/calcul" className="font-medium text-primary underline-offset-4 hover:underline">Calculul lunii</Link>
              </AlertDescription>
            </Alert>
          )}

          <div className="flex flex-wrap items-end gap-4">
            <Camp id="cauta" eticheta="Caută">
              <div className="relative">
                <Search className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" />
                <Input id="cauta" className="h-9 w-64 pl-8" placeholder="Nume sau marcă" value={cauta} onChange={(e) => setCauta(e.target.value)} />
              </div>
            </Camp>
            <Camp id="loc" eticheta="Locul de muncă">
              <Alegere id="loc" className="w-64" value={loc} onChange={(e) => alege('loc', e.target.value)}>
                <option value="">Toate</option>
                {s.locuri.map((l) => <option key={l} value={l}>{l}</option>)}
              </Alegere>
            </Camp>
            {(s.surse.length > 0 || sursa) && (
              <Camp id="sursa" eticheta="Sursa de finanțare">
                <Alegere id="sursa" className="w-56" value={sursa} onChange={(e) => alege('sursa', e.target.value)}>
                  <option value="">Toate</option>
                  {s.surse.map((x) => <option key={x} value={x}>{x}</option>)}
                </Alegere>
              </Camp>
            )}
            <div role="group" aria-label="Coloanele afișate" className="flex gap-1 pb-px">
              {vederi.map(([v, eticheta]) => (
                <Button key={v} variant={vedere === v ? 'secondary' : 'ghost'} size="sm" className="h-9" aria-pressed={vedere === v} onClick={() => setVedere(v)}>
                  {eticheta}
                </Button>
              ))}
            </div>
          </div>

          <p className="text-sm text-muted-foreground" aria-live="polite">
            {filtrat
              ? `${gasiti} din ${angajati} angajați. Totalurile de grupă și totalul general apar fără căutare.`
              : `${angajati} angajați, pe ${s.grupe.length === 1 ? 'un loc de muncă' : `${s.grupe.length} locuri de muncă`}${s.filtru ? ` (doar ${s.filtru})` : ''}.`}
          </p>

          <Table containerClassName="max-h-[calc(100vh-17rem)] overflow-y-auto rounded-lg border" className="text-sm">
            <TableHeader>
              <TableRow className="hover:bg-transparent">
                <Antet className="left-0 z-30 w-16 max-w-16 min-w-16 text-right">Marca</Antet>
                <Antet className="left-16 z-30 min-w-52">Numele</Antet>
                {vizibile.map((c) => <Antet key={c.cheie} className="z-20 min-w-24 text-right">{c.antet}</Antet>)}
              </TableRow>
            </TableHeader>
            <TableBody>
              {grupe.map((g) => (
                <Fragment key={g.locMunca}>
                  <TableRow className="hover:bg-transparent">
                    <TableCell colSpan={nrColoane} className="pt-4 pb-1.5 text-sm font-semibold">
                      <span className="sticky left-3">{g.locMunca}</span>
                    </TableCell>
                  </TableRow>
                  {g.randuri.map((r) => (
                    <TableRow key={r.marca} className="group">
                      <TableCell className="cifre sticky left-0 w-16 max-w-16 min-w-16 bg-background text-right group-hover:bg-muted">{r.marca}</TableCell>
                      <TableCell className="sticky left-16 bg-background group-hover:bg-muted">
                        {/* Funcția apare la trecerea cu mouse-ul, ca rândurile să rămână joase (un rând = o linie). */}
                        <Link to={`/angajati/${r.marca}`} title={r.functie || undefined} className="rounded-sm font-medium outline-none hover:underline focus-visible:ring-3 focus-visible:ring-ring/50">
                          {r.nume}
                        </Link>
                      </TableCell>
                      {vizibile.map((c) => (
                        <TableCell key={c.cheie} className={cn('cifre text-right', c.in === 'mereu' && 'font-medium')}>{suma(r, c, false)}</TableCell>
                      ))}
                    </TableRow>
                  ))}
                  {!filtrat && <RandTotal r={g.total} eticheta={`Total ${g.locMunca}`} coloane={vizibile} />}
                </Fragment>
              ))}
              {!filtrat && <RandTotal r={s.total} eticheta="Total general" coloane={vizibile} general />}
              {grupe.length === 0 && (
                <TableRow className="hover:bg-transparent">
                  <TableCell colSpan={nrColoane} className="py-6 text-center text-muted-foreground">Niciun angajat nu se potrivește căutării.</TableCell>
                </TableRow>
              )}
            </TableBody>
          </Table>
        </>
      )}
    </Ecran>
  )
}

/** Statul tipărit (PDF), statul în Excel și fluturașii, din același calcul ca tabelul. */
function Documente({ luna, loc, sursa }: { luna: string; loc: string; sursa: string }) {
  const [lucreaza, setLucreaza] = useState<string | null>(null)
  const [eroare, setEroare] = useState<string | null>(null)
  const fisiere: [string, string][] = [
    ['stat-de-plata/pdf', 'Statul în PDF'],
    ['stat-de-plata/excel', 'Statul în Excel'],
    ['fluturasi', 'Fluturașii'],
  ]
  return (
    <div className="ml-auto flex flex-col items-end gap-1">
      <div role="group" aria-label="Documentele lunii" className="flex flex-wrap gap-2">
        {fisiere.map(([cale, text]) => (
          <Button key={cale} variant="outline" className="h-9" disabled={lucreaza !== null}
            onClick={async () => {
              setEroare(null)
              setLucreaza(cale)
              try {
                // Locul și sursa se aplică statului; fluturașii sunt ai tuturor.
                await descarca(`/api/spital/luna/${cale}?luna=${luna}${cale.startsWith('stat') ? filtruStat(loc, sursa) : ''}`)
              } catch (e) {
                setEroare(e instanceof Error ? e.message : 'Fișierul nu s-a putut face.')
              } finally {
                setLucreaza(null)
              }
            }}>
            <Download />
            {lucreaza === cale ? 'Se pregătește…' : text}
          </Button>
        ))}
      </div>
      {eroare && <p role="alert" className="text-sm text-destructive">{eroare}</p>}
    </div>
  )
}

function Antet({ className, children }: { className?: string; children: ReactNode }) {
  return <TableHead className={cn('sticky top-0 h-auto bg-background py-2 align-bottom whitespace-normal', className)}>{children}</TableHead>
}

function RandTotal({ r, eticheta, coloane: cols, general }: { r: RandStat; eticheta: string; coloane: Coloana[]; general?: boolean }) {
  const fundal = general ? 'bg-accent' : 'bg-secondary'
  return (
    <TableRow className={cn('font-medium', general ? 'border-t-2 bg-accent hover:bg-accent' : 'bg-secondary hover:bg-secondary')}>
      <TableCell className={cn('sticky left-0 w-16 max-w-16 min-w-16', fundal)} />
      <TableCell className={cn('sticky left-16', fundal)}>{eticheta}</TableCell>
      {cols.map((c) => <TableCell key={c.cheie} className="cifre text-right">{suma(r, c, true)}</TableCell>)}
    </TableRow>
  )
}

function Ecran({ subtitlu, children }: { subtitlu?: string; children: ReactNode }) {
  return (
    <div className="mx-auto max-w-[96rem] space-y-5">
      <header className="space-y-1">
        <h1 className="text-3xl">Stat de plată</h1>
        {subtitlu && <p className="text-muted-foreground first-letter:uppercase">{subtitlu}</p>}
      </header>
      {children}
    </div>
  )
}
