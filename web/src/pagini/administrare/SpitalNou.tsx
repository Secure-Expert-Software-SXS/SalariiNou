import { ArrowLeft, Check } from 'lucide-react'
import { type ReactNode, useEffect, useRef, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { Link, useBlocker, useNavigate } from 'react-router'
import { ParolaProvizorie } from '@/components/ConturiSpital'
import { Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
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
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { codDinNume, cuiFaraRo, esteCodValid, esteCuiValid, type SpitalPusInFunctiune } from '@/lib/administrare'
import { api } from '@/lib/api'
import { useTrimitere } from '@/lib/formular'
import { cn } from '@/lib/utils'

interface Valori {
  nume: string
  cui: string
  adresa: string
  cod: string
  /** „da”: configurarea din șablonul național; „nu”: baza rămâne goală, pentru importul din programul vechi. */
  dinSablon: 'da' | 'nu'
  administrator: { email: string; numeComplet: string }
}

// Pașii și câmpurile pe care le verifică fiecare înainte de „Continuă”.
const pasi = [
  { titlu: 'Datele spitalului', campuri: ['nume', 'cui', 'adresa', 'cod'] },
  { titlu: 'Cum începe', campuri: ['dinSablon'] },
  { titlu: 'Primul administrator', campuri: ['administrator'] },
  { titlu: 'Confirmare', campuri: [] },
] as const

function pasulCampului(cale: string): number {
  const i = pasi.findIndex((p) => p.campuri.some((c) => cale === c || cale.startsWith(`${c}.`)))
  return i < 0 ? pasi.length - 1 : i
}

/**
 * Punerea în funcțiune a unui spital nou (super-admin), pas cu pas: datele spitalului, configurarea (șablonul național sau
 * baza goală pentru import), primul administrator. La sfârșit se arată o singură dată parola provizorie a administratorului.
 */
export function SpitalNou() {
  const navigheaza = useNavigate()
  const [pas, setPas] = useState(0)
  const [atins, setAtins] = useState(0)
  const [gata, setGata] = useState<SpitalPusInFunctiune | null>(null)
  // Codul se propune din nume până când îl scrie cineva de mână.
  const [codScrisDeMana, setCodScrisDeMana] = useState(false)
  const deFocalizat = useRef<string | null>(null)
  const [focalizare, setFocalizare] = useState(0)

  const form = useForm<Valori>({
    defaultValues: { nume: '', cui: '', adresa: '', cod: '', dinSablon: 'da', administrator: { email: '', numeComplet: '' } },
  })
  const nume = useWatch({ control: form.control, name: 'nume' })
  useEffect(() => {
    if (!codScrisDeMana) form.setValue('cod', codDinNume(nume))
  }, [nume, codScrisDeMana, form])

  const deschide = (i: number) => {
    setPas(i)
    setAtins((a) => Math.max(a, i))
    window.scrollTo({ top: 0 })
  }

  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) =>
      api.post<SpitalPusInFunctiune>('/api/admin/spitale', {
        cod: v.cod.trim(),
        nume: v.nume,
        cui: v.cui,
        adresa: v.adresa,
        dinSablon: v.dinSablon === 'da',
        administrator: v.administrator,
      }),
    {
      deReincarcat: [['admin-spitale']],
      confirmare: 'Spitalul a fost pus în funcțiune.',
      dupa: (r) => setGata(r),
      laEroare: (cai) => {
        if (cai.length === 0) return
        const tinta = Math.min(...cai.map(pasulCampului))
        deschide(tinta)
        deFocalizat.current = cai.find((c) => pasulCampului(c) === tinta) ?? null
        setFocalizare((n) => n + 1)
      },
    },
  )

  useEffect(() => {
    if (deFocalizat.current) form.setFocus(deFocalizat.current as never)
    deFocalizat.current = null
  }, [focalizare, pas, form])

  async function continua() {
    const ok = await form.trigger(pasi[pas].campuri as never, { shouldFocus: true })
    if (ok) deschide(pas + 1)
  }

  const blocare = useBlocker(
    ({ currentLocation, nextLocation }) => !gata && form.formState.isDirty && currentLocation.pathname !== nextLocation.pathname,
  )

  if (gata) {
    return (
      <Pagina>
        <header className="space-y-1">
          <h1 className="text-3xl">{gata.spital.nume} este gata</h1>
          <p className="max-w-prose text-muted-foreground">
            {gata.spital.configurat
              ? 'Spitalul are configurarea din șablonul național. Administratorul lui poate intra și începe lucrul.'
              : 'Baza spitalului e goală și așteaptă datele din programul vechi. Administratorul poate intra de pe acum.'}
          </p>
        </header>
        <ParolaProvizorie p={gata.administrator} gata={() => navigheaza(`/administrare/spitale/${gata.spital.cod}`)} />
      </Pagina>
    )
  }

  const e = form.formState.errors
  return (
    <Pagina>
      <header className="space-y-1">
        <h1 className="text-3xl">Spital nou</h1>
        <p className="text-muted-foreground">Pas cu pas. Nimic nu se creează până la confirmare.</p>
      </header>

      <nav aria-label="Pașii punerii în funcțiune">
        <ol className="flex flex-wrap gap-x-1 gap-y-2">
          {pasi.map((p, i) => {
            const facut = i < pas
            return (
              <li key={p.titlu}>
                <button
                  type="button"
                  disabled={i > atins || seSalveaza}
                  aria-current={i === pas ? 'step' : undefined}
                  onClick={() => deschide(i)}
                  className={cn(
                    'inline-flex h-8 items-center gap-2 rounded-md px-2.5 text-sm text-muted-foreground transition-colors hover:bg-muted hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring disabled:pointer-events-none disabled:opacity-50',
                    i === pas && 'bg-accent font-medium text-foreground',
                  )}
                >
                  <span
                    className={cn(
                      'cifre flex size-5 items-center justify-center rounded-full border text-xs',
                      (i === pas || facut) && 'border-primary bg-primary text-primary-foreground',
                    )}
                  >
                    {facut ? <Check className="size-3" aria-hidden /> : i + 1}
                  </span>
                  {p.titlu}
                </button>
              </li>
            )
          })}
        </ol>
      </nav>

      <form
        className="max-w-4xl space-y-5 rounded-lg border bg-card p-5"
        noValidate
        onSubmit={(ev) => {
          ev.preventDefault()
          if (pas === pasi.length - 1) void trimite()
          else void continua()
        }}
      >
        <h2 className="text-lg">{pasi[pas].titlu}</h2>
        <ProblemeFormular probleme={probleme} />

        {pas === 0 && (
          <GrilaCampuri>
            <Camp id="nume" eticheta="Numele spitalului" eroare={e.nume?.message} lat>
              <Input id="nume" className="h-9" autoFocus autoComplete="off" aria-invalid={!!e.nume}
                {...form.register('nume', { validate: (v) => v.trim() !== '' || 'Scrieți numele spitalului.' })} />
            </Camp>
            <Camp id="cui" eticheta="Codul fiscal (CUI)" eroare={e.cui?.message} explicatie="Cu sau fără „RO”; în D112 se trece doar cu cifre.">
              <Input id="cui" className="cifre h-9" autoComplete="off" aria-invalid={!!e.cui}
                {...form.register('cui', {
                  validate: (v) =>
                    cuiFaraRo(v) === ''
                      ? 'Scrieți codul fiscal (CUI) al spitalului; e nevoie de el în D112.'
                      : esteCuiValid(v) || 'CUI-ul nu e corect: cifra de control nu se potrivește. Verificați-l pe certificatul de înregistrare.',
                })} />
            </Camp>
            <Camp id="cod" eticheta="Codul spitalului în program" eroare={e.cod?.message}
              explicatie="Se propune din nume. Litere mici fără diacritice, cifre și „_”. Nu se mai schimbă după creare.">
              <Input id="cod" className="h-9" autoComplete="off" aria-invalid={!!e.cod}
                {...form.register('cod', {
                  onChange: () => setCodScrisDeMana(true),
                  validate: (v) =>
                    v.trim() === ''
                      ? 'Scrieți codul spitalului (ex. sm_pitesti).'
                      : esteCodValid(v.trim()) || 'Codul are 2–30 de caractere: litere mici fără diacritice, cifre și „_”, începând cu o literă.',
                })} />
            </Camp>
            <Camp id="adresa" eticheta="Adresa" eroare={e.adresa?.message} explicatie="Localitatea, strada și numărul, ca în actele spitalului." lat>
              <Input id="adresa" className="h-9" autoComplete="off" aria-invalid={!!e.adresa} {...form.register('adresa')} />
            </Camp>
          </GrilaCampuri>
        )}

        {pas === 1 && (
          <fieldset className="space-y-3">
            <legend className="sr-only">Cum începe spitalul</legend>
            <Varianta valoare="da" titlu="Din șablonul național" form={form}>
              Parametrii legali de acum (salariul minim, contribuțiile, deducerea personală), nomenclatoarele naționale și
              setările obișnuite. Pentru spitalele care își introduc angajații în program.
            </Varianta>
            <Varianta valoare="nu" titlu="Cu datele din programul vechi" form={form}>
              Baza spitalului rămâne goală până la importul din programul vechi, care aduce angajații, sporurile și setările
              lui. Dacă importul nu mai vine, configurarea din șablon se poate face și mai târziu, din fișa spitalului.
            </Varianta>
          </fieldset>
        )}

        {pas === 2 && (
          <>
            <GrilaCampuri>
              <Camp id="administrator.email" eticheta="E-mail" eroare={e.administrator?.email?.message} explicatie="Cu el intră în program." lat>
                <Input id="administrator.email" type="email" className="h-9" autoFocus autoComplete="off" aria-invalid={!!e.administrator?.email}
                  {...form.register('administrator.email', { validate: (v) => v.trim() !== '' || 'Scrieți adresa de e-mail a administratorului spitalului.' })} />
              </Camp>
              <Camp id="administrator.numeComplet" eticheta="Numele și prenumele" eroare={e.administrator?.numeComplet?.message} lat>
                <Input id="administrator.numeComplet" className="h-9" autoComplete="off" aria-invalid={!!e.administrator?.numeComplet}
                  {...form.register('administrator.numeComplet', { validate: (v) => v.trim() !== '' || 'Scrieți numele și prenumele administratorului.' })} />
              </Camp>
            </GrilaCampuri>
            <Nota>
              Administratorul spitalului face conturile colegilor lui. Primește o parolă provizorie, pe care o schimbă la prima intrare.
            </Nota>
          </>
        )}

        {pas === 3 && <Rezumat v={form.getValues()} deschide={deschide} />}

        <div className="flex flex-wrap gap-2 border-t pt-4">
          {pas > 0 && (
            <Button type="button" variant="outline" className="h-9" disabled={seSalveaza} onClick={() => deschide(pas - 1)}>
              Înapoi
            </Button>
          )}
          <Button type="submit" className="h-9" disabled={seSalveaza}>
            {pas === pasi.length - 1 ? (seSalveaza ? 'Se creează spitalul…' : 'Pune spitalul în funcțiune') : 'Continuă'}
          </Button>
          <Link to="/administrare" className="ml-auto inline-flex h-9 items-center px-2 text-sm text-muted-foreground hover:text-foreground focus-visible:underline">
            Renunță
          </Link>
        </div>
      </form>

      <AlertDialog open={blocare.state === 'blocked'} onOpenChange={(d) => !d && blocare.reset?.()}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Ieșiți fără să creați spitalul?</AlertDialogTitle>
            <AlertDialogDescription>Datele scrise până acum se pierd.</AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Rămân aici</AlertDialogCancel>
            <AlertDialogAction variant="destructive" onClick={() => blocare.proceed?.()}>
              Ies fără să salvez
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </Pagina>
  )
}

function Varianta({ valoare, titlu, form, children }: {
  valoare: Valori['dinSablon']
  titlu: string
  form: ReturnType<typeof useForm<Valori>>
  children: ReactNode
}) {
  const id = `dinSablon-${valoare}`
  return (
    <label htmlFor={id} className="flex max-w-2xl cursor-pointer gap-3 rounded-lg border p-4 has-[:checked]:border-primary has-[:checked]:bg-accent/40">
      <input id={id} type="radio" value={valoare} className="mt-1 size-4 accent-primary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
        {...form.register('dinSablon')} />
      <span className="space-y-1">
        <span className="block font-medium">{titlu}</span>
        <span className="block text-sm text-muted-foreground">{children}</span>
      </span>
    </label>
  )
}

function Rezumat({ v, deschide }: { v: Valori; deschide: (pas: number) => void }) {
  return (
    <div className="space-y-5">
      <dl className="grid gap-x-8 gap-y-5 sm:grid-cols-2">
        <Bloc titlu="Spitalul" pas={0} deschide={deschide}>
          {v.nume}
          <span className="cifre block text-muted-foreground">CUI {cuiFaraRo(v.cui)}, cod în program {v.cod}</span>
          {v.adresa && <span className="block text-muted-foreground">{v.adresa}</span>}
        </Bloc>
        <Bloc titlu="Cum începe" pas={1} deschide={deschide}>
          {v.dinSablon === 'da' ? 'Din șablonul național' : 'Cu datele din programul vechi (baza rămâne goală până la import)'}
        </Bloc>
        <Bloc titlu="Primul administrator" pas={2} deschide={deschide}>
          {v.administrator.numeComplet}
          <span className="block text-muted-foreground">{v.administrator.email}</span>
        </Bloc>
      </dl>
      <Nota>
        La „Pune spitalul în funcțiune” se creează baza de date a spitalului și cheia lui pentru CNP-uri, apoi contul
        administratorului. Durează câteva secunde.
      </Nota>
    </div>
  )
}

function Bloc({ titlu, pas, deschide, children }: { titlu: string; pas: number; deschide: (pas: number) => void; children: ReactNode }) {
  return (
    <div>
      <dt className="flex items-baseline justify-between gap-3 text-sm text-muted-foreground">
        {titlu}
        <button type="button" className="text-primary underline-offset-4 hover:underline focus-visible:underline" onClick={() => deschide(pas)}
          aria-label={`Modifică: ${titlu}`}>
          Modifică
        </button>
      </dt>
      <dd className="mt-1">{children}</dd>
    </div>
  )
}

function Nota({ children }: { children: ReactNode }) {
  return <p className="max-w-prose text-sm text-muted-foreground">{children}</p>
}

function Pagina({ children }: { children: ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <Link to="/administrare" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground">
        <ArrowLeft className="size-4" />
        Spitale
      </Link>
      {children}
    </div>
  )
}
