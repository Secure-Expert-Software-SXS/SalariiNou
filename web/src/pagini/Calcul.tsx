import { useMutation, useQueryClient } from '@tanstack/react-query'
import { RefreshCw } from 'lucide-react'
import { type ReactNode, useState } from 'react'
import { Link } from 'react-router'
import { toast } from 'sonner'
import { Alert, AlertDescription } from '@/components/ui/alert'
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button, buttonVariants } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useLuna } from '@/lib/angajati'
import { api, EroareApi } from '@/lib/api'
import {
  type ProblemaLuna,
  type RezultatCalculLuna,
  cheiCalcul,
  schimbatDupaCalcul,
  useStatDePlata,
  useVerificareInchidere,
  useVerificareLuna,
} from '@/lib/calcul'
import { formatDataOra, formatLei, numeLuna } from '@/lib/format'
import { poateScrie, useEu } from '@/lib/sesiune'
import { cn } from '@/lib/utils'
import { GradatiiNoi } from './calcul/GradatiiNoi'

/**
 * Calculul lunii de lucru: unde a rămas (calculată sau nu, s-au schimbat datele după calcul), lista de probleme
 * dinainte de calcul și butonul „Calculează luna”. Rezultatul pe angajați e în statul de plată.
 */
export function Calcul() {
  const luna = useLuna()
  const pornita = luna.data?.pornita === true
  const verificare = useVerificareLuna(pornita)
  const stat = useStatDePlata(pornita ? luna.data?.lunaDeLucru : undefined)
  const inchidere = useVerificareInchidere(pornita)
  const scrie = poateScrie(useEu().data)

  const qc = useQueryClient()
  const [intrebare, setIntrebare] = useState(false)
  const calcul = useMutation({
    mutationFn: () => api.post<RezultatCalculLuna>('/api/spital/luna/calcul'),
    onSuccess: async (r) => {
      await Promise.all(cheiCalcul.map((k) => qc.invalidateQueries({ queryKey: k })))
      toast.success(
        r.necalculati > 0
          ? `Luna a fost calculată: ${r.calculati} angajați; ${r.necalculati} nu s-au putut calcula.`
          : `Luna a fost calculată: ${r.calculati} angajați.`,
      )
    },
    onError: (e) => toast.error(e instanceof EroareApi ? e.message : 'Calculul nu s-a putut face. Încercați din nou.'),
  })

  const eroare = luna.error ?? stat.error
  if (eroare) {
    return (
      <Ecran titlu="Calculul lunii">
        <p className="text-destructive">{eroare.message}</p>
        <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
      </Ecran>
    )
  }
  if (!luna.data || (pornita && !stat.data)) {
    return (
      <Ecran titlu="Calculul lunii">
        <div className="space-y-4" aria-busy="true" aria-label="Se încarcă">
          <Skeleton className="h-28" />
          <Skeleton className="h-64" />
        </div>
      </Ecran>
    )
  }
  if (!pornita) {
    return (
      <Ecran titlu="Calculul lunii">
        <p className="text-muted-foreground">Luna de lucru nu e pornită. Porniți-o din ecranul lunii de lucru.</p>
        <Link to="/luna" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Luna de lucru</Link>
      </Ecran>
    )
  }

  const s = stat.data!
  const schimbat = schimbatDupaCalcul(inchidere.data)
  const v = verificare.data
  const angajatiCalculati = s.grupe.reduce((n, g) => n + g.randuri.length, 0)

  return (
    <Ecran titlu="Calculul lunii" subtitlu={numeLuna(luna.data.lunaDeLucru)}>
      {/* Unde a rămas luna */}
      <section aria-labelledby="stare" className="space-y-4">
        <h2 id="stare" className="sr-only">Starea calculului</h2>
        {s.dataCalcul ? (
          <>
            <p>
              Luna a fost calculată pe <span className="cifre">{formatDataOra(s.dataCalcul)}</span>.
            </p>
            <dl className="grid max-w-3xl gap-6 sm:grid-cols-3">
              <Cifra eticheta="Angajați calculați" valoare={String(angajatiCalculati)} />
              <Cifra eticheta="Venit brut, total" valoare={`${formatLei(s.total.venitBrut)} lei`} />
              <Cifra eticheta="De plată, total" valoare={`${formatLei(s.total.dePlata)} lei`} />
            </dl>
            {schimbat ? (
              <Alert>
                <AlertDescription>{schimbat}</AlertDescription>
              </Alert>
            ) : (
              <Link to="/stat-de-plata" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Vezi statul de plată</Link>
            )}
          </>
        ) : (
          <p className="text-muted-foreground">Luna nu a fost calculată încă.</p>
        )}
      </section>

      {/* Verificarea dinainte și calculul */}
      <section aria-labelledby="verificare" className="space-y-4 border-t pt-6">
        <div className="flex flex-wrap items-baseline justify-between gap-3">
          <h2 id="verificare" className="text-xl">Verificarea datelor</h2>
          <Button variant="ghost" size="sm" disabled={verificare.isFetching} onClick={() => verificare.refetch()}>
            <RefreshCw className={cn(verificare.isFetching && 'motion-safe:animate-spin')} />
            Verifică din nou
          </Button>
        </div>

        {verificare.error ? (
          <p className="text-destructive">{verificare.error.message}</p>
        ) : !v ? (
          <p className="text-muted-foreground" aria-live="polite">Se verifică datele lunii…</p>
        ) : (
          <>
            <p aria-live="polite">
              {v.angajati === 1 ? 'Un angajat de calculat.' : `${v.angajati} angajați de calculat.`}{' '}
              {v.problemeGrave > 0 ? (
                <span className="font-medium text-destructive">
                  {v.problemeGrave === 1
                    ? 'Unul nu se poate calcula până nu se repară datele lui.'
                    : `${v.problemeGrave} nu se pot calcula până nu se repară datele lor.`}
                </span>
              ) : v.probleme.length > 0 ? (
                'Toți se pot calcula; mai jos sunt câteva lucruri de verificat.'
              ) : (
                'Nicio problemă: toți se pot calcula.'
              )}
            </p>
            <Probleme probleme={v.probleme} scrie={scrie} />
          </>
        )}

        <div className="flex flex-wrap items-center gap-3 border-t pt-4">
          {scrie ? (
            <>
              <Button className="h-10 px-5" disabled={calcul.isPending} onClick={() => (s.dataCalcul ? setIntrebare(true) : calcul.mutate())}>
                {calcul.isPending ? 'Se calculează…' : s.dataCalcul ? 'Calculează luna din nou' : 'Calculează luna'}
              </Button>
              {s.dataCalcul && (
                <AlertDialog open={intrebare} onOpenChange={setIntrebare}>
                  <AlertDialogContent>
                    <AlertDialogHeader>
                      <AlertDialogTitle>Calculați din nou luna {numeLuna(s.luna)}?</AlertDialogTitle>
                      <AlertDialogDescription>
                        Rezultatele calculului din {formatDataOra(s.dataCalcul)} se înlocuiesc cu cele noi, făcute cu datele de acum.
                        Statul de plată, fluturașii, plata pe card și D112 se iau apoi din calculul nou.
                      </AlertDialogDescription>
                    </AlertDialogHeader>
                    <AlertDialogFooter>
                      <AlertDialogCancel>Nu calculez</AlertDialogCancel>
                      <AlertDialogAction onClick={() => { setIntrebare(false); calcul.mutate() }}>Calculează din nou</AlertDialogAction>
                    </AlertDialogFooter>
                  </AlertDialogContent>
                </AlertDialog>
              )}
              <span className="text-sm text-muted-foreground">
                {v && v.problemeGrave > 0
                  ? 'Ceilalți angajați se calculează; cei cu probleme rămân necalculați până la un calcul nou.'
                  : s.dataCalcul
                    ? 'Calculul nou înlocuiește rezultatele de acum ale lunii.'
                    : 'Se calculează toți angajații activi ai lunii.'}
              </span>
            </>
          ) : (
            <p className="text-sm text-muted-foreground">Calculul îl face salarizarea.</p>
          )}
        </div>
      </section>
    </Ecran>
  )
}

const pePagina = 10

/** Problemele, pe tipuri: întâi cele care opresc calculul unui angajat, apoi cele de verificat. */
function Probleme({ probleme, scrie }: { probleme: ProblemaLuna[]; scrie: boolean }) {
  const tipuri = [...new Set(probleme.map((p) => p.tip))].sort((a, b) => {
    const ga = probleme.some((p) => p.tip === a && p.grava)
    const gb = probleme.some((p) => p.tip === b && p.grava)
    return ga === gb ? 0 : ga ? -1 : 1
  })
  return (
    <div className="space-y-6">
      {tipuri.map((tip) => <GrupaProbleme key={tip} tip={tip} probleme={probleme.filter((p) => p.tip === tip)} scrie={scrie} />)}
    </div>
  )
}

/** Tipul problemelor D112 (ca `VerificareD112.TipProbleme` pe server): nu opresc calculul, dar opresc închiderea. */
const tipD112 = 'Greșeli în declarația D112'

/** Tipul problemelor de gradație (ca `CalculLuna.Tipuri.Gradatie`): se repară cu butonul „Pune gradația nouă”. */
const tipGradatie = 'Angajați cu grad / gradație eronată'

/**
 * Problemele care nu opresc calculul, dar opresc închiderea lunii (ca `ServiciuInchidere.ProblemeCareOpresc` pe server,
 * în afară de cele grave): calculul lor ar fi greșit sau plata imposibilă.
 */
const opresteInchiderea = new Set([
  tipD112,
  tipGradatie,
  'Salariul de încadrare sub nivelul salariului minim pe economie',
  'Rest de plată negativ',
])

/** Partea fișei unde se repară o problemă de acest fel (butonul „Fișa” duce direct acolo). */
const sectiuneFisa: Record<string, string> = {
  'Baze de calcul necompletate': 'incadrare',
  'Salariul de încadrare sub nivelul salariului minim pe economie': 'incadrare',
  'Angajați cu grad / gradație eronată': 'incadrare',
  'Angajați care au schimbat sporul de vechime': 'vechime',
  'Angajați fără cont bancar': 'contract',
}

function GrupaProbleme({ tip, probleme, scrie }: { tip: string; probleme: ProblemaLuna[]; scrie: boolean }) {
  const [toate, setToate] = useState(false)
  const grava = probleme.some((p) => p.grava)
  const vizibile = toate ? probleme : probleme.slice(0, pePagina)
  return (
    <div className="space-y-2">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="font-medium">
          {tip} <span className="cifre font-normal text-muted-foreground">({probleme.length})</span>
        </h3>
        {tip === tipGradatie && scrie && <GradatiiNoi />}
      </div>
      <p className={cn('text-sm', grava || opresteInchiderea.has(tip) ? 'text-destructive' : 'text-muted-foreground')}>
        {grava
          ? 'Angajatul nu se calculează și luna nu se poate închide: reparați datele, apoi calculați din nou.'
          : tip === tipD112
            ? 'Nu opresc calculul, dar opresc închiderea lunii: ANAF ar respinge declarația. Reparați datele, apoi calculați din nou.'
            : opresteInchiderea.has(tip)
              ? 'Nu opresc calculul, dar opresc închiderea lunii. Reparați datele, apoi calculați din nou.'
              : 'Nu opresc calculul; verificați că e corect așa.'}
      </p>
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead className="w-20 text-right">Marca</TableHead>
            <TableHead>Numele</TableHead>
            <TableHead>Ce e de văzut</TableHead>
            <TableHead><span className="sr-only">Unde se repară</span></TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {vizibile.map((p, i) => (
            <TableRow key={`${p.marca}-${i}`}>
              <TableCell className="cifre text-right">{p.marca === 0 ? '' : p.marca}</TableCell>
              <TableCell>{p.marca === 0 ? 'Spitalul (totaluri)' : p.nume}</TableCell>
              <TableCell className="min-w-72 whitespace-normal">{p.mesaj}</TableCell>
              <TableCell className="text-right">
                {p.marca !== 0 && (
                  <div className="inline-flex gap-1">
                    <Link to={`/angajati/${p.marca}${sectiuneFisa[tip] ? `?sectiune=${sectiuneFisa[tip]}` : ''}`} className={buttonVariants({ variant: 'ghost', size: 'sm' })}>Fișa</Link>
                    <Link to={`/luna?marca=${p.marca}`} className={buttonVariants({ variant: 'ghost', size: 'sm' })}>Luna</Link>
                  </div>
                )}
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
      {probleme.length > pePagina && (
        <Button variant="ghost" size="sm" onClick={() => setToate(!toate)}>
          {toate ? 'Arată mai puține' : `Arată toate (${probleme.length})`}
        </Button>
      )}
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

function Ecran({ titlu, subtitlu, children }: { titlu: string; subtitlu?: string; children: ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl">{titlu}</h1>
        {subtitlu && <p className="text-muted-foreground first-letter:uppercase">{subtitlu}</p>}
      </header>
      {children}
    </div>
  )
}
