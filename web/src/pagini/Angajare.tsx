import { useMutation } from '@tanstack/react-query'
import { ArrowLeft, Check, Plus, Trash2 } from 'lucide-react'
import { type ReactNode, useEffect, useRef, useState } from 'react'
import { FormProvider, useFieldArray, useForm, useFormContext, useWatch } from 'react-hook-form'
import { Link, useBlocker, useNavigate } from 'react-router'
import { Alegere, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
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
import { Skeleton } from '@/components/ui/skeleton'
import {
  type AltContract,
  type FisaAngajat,
  type Nomenclatoare,
  denumire,
  numeFelContract,
  useLuna,
  useNomenclatoare,
} from '@/lib/angajati'
import { api, EroareApi } from '@/lib/api'
import { formatData, formatLei } from '@/lib/format'
import { numar, useTrimitere } from '@/lib/formular'
import { poateScrie, useEu } from '@/lib/sesiune'
import { cn } from '@/lib/utils'
import {
  type ValoriContract,
  type ValoriIncadrare,
  type ValoriPersonale,
  type ValoriVechime,
  dateContract,
  dateIncadrare,
  datePersonale,
  dateVechime,
  valoriContract,
  valoriIncadrare,
  valoriPersonale,
  valoriVechime,
} from '@/lib/valoriAngajat'
import { CampuriContract, CampuriIncadrare, CampuriPersonale, CampuriVechime } from './fisa/campuri'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'

interface SporNou {
  sporId: string
  valoare: string
}

interface Valori {
  persoana: ValoriPersonale
  persoanaExistenta: boolean
  marca: string
  dataAngajare: string
  contract: ValoriContract
  incadrare: ValoriIncadrare
  vechime: ValoriVechime
  sporuri: SporNou[]
}

/** Persoana găsită după CNP (are deja un contract în spital, activ sau încheiat). */
interface PersoanaGasita {
  id: number
  nume: string
  prenume: string
  contracte: AltContract[]
}

// Pașii angajării și ce câmpuri (căi din formular) verifică fiecare înainte de „Continuă”.
const pasi = [
  { titlu: 'CNP', campuri: ['persoana.cnp'] },
  { titlu: 'Date personale', campuri: ['persoana'] },
  { titlu: 'Contract', campuri: ['dataAngajare', 'marca', 'contract'] },
  { titlu: 'Încadrare și salariu', campuri: ['incadrare'] },
  { titlu: 'Vechime', campuri: ['vechime'] },
  { titlu: 'Sporuri', campuri: ['sporuri'] },
  { titlu: 'Confirmare', campuri: [] },
] as const

/** Pasul pe care stă un câmp (o cale din formular), ca după o greșeală de la server să se deschidă pasul lui. */
function pasulCampului(cale: string): number {
  if (cale === 'persoana.cnp') return 0
  const i = pasi.findIndex((p) => p.campuri.some((c) => cale === c || cale.startsWith(`${c}.`)))
  return i < 0 ? pasi.length - 1 : i
}

/** Angajarea ghidată, pas cu pas: CNP, date personale, contract, încadrare, vechime, sporuri, confirmare. */
export function Angajare() {
  const eu = useEu()
  const luna = useLuna()
  const nom = useNomenclatoare()

  if (eu.data && !poateScrie(eu.data)) {
    return (
      <Pagina>
        <h1 className="text-3xl">Angajare</h1>
        <p className="text-muted-foreground">Contul dumneavoastră poate doar citi datele. Angajările le face salarizarea.</p>
      </Pagina>
    )
  }
  const eroare = luna.error ?? nom.error
  if (eroare) {
    return (
      <Pagina>
        <h1 className="text-3xl">Angajare</h1>
        <p className="text-destructive">{eroare.message}</p>
        <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
      </Pagina>
    )
  }
  if (!luna.data || !nom.data) {
    return (
      <Pagina>
        <div className="space-y-3" aria-busy="true" aria-label="Se încarcă">
          <Skeleton className="h-8 w-48" />
          <Skeleton className="h-10 w-full max-w-3xl" />
          <Skeleton className="h-64 max-w-3xl" />
        </div>
      </Pagina>
    )
  }
  return <Formular lunaDeLucru={luna.data.lunaDeLucru} nom={nom.data} />
}

function Formular({ lunaDeLucru, nom }: { lunaDeLucru: string; nom: Nomenclatoare }) {
  const navigheaza = useNavigate()
  const [pas, setPas] = useState(0)
  // Cel mai îndepărtat pas atins: până la el se poate sări direct, din lista pașilor.
  const [atins, setAtins] = useState(0)
  const [gasita, setGasita] = useState<PersoanaGasita | null>(null)
  const [cnpVerificat, setCnpVerificat] = useState<string | null>(null)
  // După salvare se pleacă la fișă fără întrebarea „Ieșiți din angajare?”.
  const salvat = useRef(false)
  // Câmpul greșit în care merge cursorul după ce pasul lui apare pe ecran.
  const deFocalizat = useRef<string | null>(null)
  const [focalizare, setFocalizare] = useState(0)

  const form = useForm<Valori>({
    defaultValues: {
      persoana: valoriPersonale(),
      persoanaExistenta: false,
      marca: '',
      dataAngajare: lunaDeLucru,
      contract: valoriContract(),
      incadrare: valoriIncadrare(),
      vechime: valoriVechime(),
      sporuri: [],
    },
  })
  const cnp = useWatch({ control: form.control, name: 'persoana.cnp' })
  const existenta = useWatch({ control: form.control, name: 'persoanaExistenta' })
  // CNP-ul schimbat după verificare: se verifică din nou înainte de pașii următori.
  const cnpSchimbat = cnpVerificat !== null && cnp.trim() !== cnpVerificat

  const deschide = (i: number) => {
    setPas(i)
    setAtins((a) => Math.max(a, i))
    window.scrollTo({ top: 0 })
  }

  const cautare = useMutation({
    mutationFn: (c: string) => api.post<{ persoana: PersoanaGasita | null }>('/api/spital/persoane/cauta-cnp', { cnp: c }),
    onSuccess: (r, c) => {
      setCnpVerificat(c)
      setGasita(r.persoana)
      if (!r.persoana) {
        form.setValue('persoanaExistenta', false)
        setAtins(0)
        deschide(1)
      }
    },
    onError: (e) => {
      const mesaj = e instanceof EroareApi ? (e.campuri.cnp?.join(' ') ?? e.message) : 'CNP-ul nu s-a putut verifica. Încercați din nou.'
      form.setError('persoana.cnp', { type: 'server', message: mesaj }, { shouldFocus: true })
    },
  })

  /** Persoana are deja un contract: se adaugă doar contractul nou, datele personale rămân cele din fișa ei. */
  function contractNou(p: PersoanaGasita) {
    const activ = p.contracte.some((c) => c.dataIncetare === null)
    form.setValue('persoanaExistenta', true)
    form.setValue('contract.locDeMuncaPrincipal', activ ? 'nu' : 'da')
    setAtins(1)
    deschide(2)
  }

  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) =>
      api.post<FisaAngajat>('/api/spital/angajati', {
        persoana: datePersonale(v.persoana),
        persoanaExistenta: v.persoanaExistenta,
        marca: numar(v.marca),
        dataAngajare: v.dataAngajare,
        contract: dateContract(v.contract),
        incadrare: dateIncadrare(v.incadrare),
        vechime: dateVechime(v.vechime),
        sporuri: v.sporuri.map((s) => ({ sporId: Number(s.sporId) || 0, valoare: numar(s.valoare) ?? 0 })),
      }),
    {
      deReincarcat: [['angajati'], ['rezumat'], ['stat-de-plata'], ['inchidere']],
      confirmare: 'Angajarea a fost salvată.',
      dupa: (f) => {
        salvat.current = true
        navigheaza(`/angajati/${f.marca}`)
      },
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
    if (pas === 0) {
      const c = cnp.trim()
      if (c === '') {
        form.setError('persoana.cnp', { type: 'manual', message: 'Scrieți CNP-ul persoanei.' }, { shouldFocus: true })
        return
      }
      if (c === cnpVerificat && !gasita) deschide(1)
      else if (c !== cnpVerificat) cautare.mutate(c)
      return
    }
    const ok = await form.trigger(pasi[pas].campuri as never, { shouldFocus: true })
    if (ok) deschide(pas + 1)
  }

  // Ieșirea din angajare cu date scrise și nesalvate se confirmă.
  const modificat = form.formState.isDirty
  const blocare = useBlocker(
    ({ currentLocation, nextLocation }) => !salvat.current && modificat && currentLocation.pathname !== nextLocation.pathname,
  )

  const sare = (i: number) => !(existenta && i === 1)

  return (
    <Pagina>
      <header className="space-y-1">
        <h1 className="text-3xl">Angajare</h1>
        <p className="text-muted-foreground">Pas cu pas. Nimic nu se salvează până la confirmare.</p>
      </header>

      <nav aria-label="Pașii angajării">
        <ol className="flex flex-wrap gap-x-1 gap-y-2">
          {pasi.map((p, i) => {
            const accesibil = i <= atins && !cnpSchimbat && sare(i) && !seSalveaza
            const facut = i < pas && sare(i)
            return (
              <li key={p.titlu}>
                <button
                  type="button"
                  disabled={!accesibil}
                  aria-current={i === pas ? 'step' : undefined}
                  onClick={() => deschide(i)}
                  className={cn(
                    'inline-flex h-8 items-center gap-2 rounded-md px-2.5 text-sm text-muted-foreground transition-colors hover:bg-muted hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring disabled:pointer-events-none disabled:opacity-50',
                    i === pas && 'bg-accent font-medium text-foreground',
                    !sare(i) && 'line-through',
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

      <FormProvider {...form}>
        <form
          className="max-w-4xl space-y-5 rounded-lg border bg-card p-5"
          noValidate
          onSubmit={(e) => {
            e.preventDefault()
            if (pas === pasi.length - 1) void trimite()
            else void continua()
          }}
        >
          <h2 className="text-lg">{pasi[pas].titlu}</h2>
          <ProblemeFormular probleme={probleme} />

          {pas === 0 && (
            <PasCnp
              cautaAcum={cautare.isPending}
              gasita={!cnpSchimbat ? gasita : null}
              laContractNou={contractNou}
            />
          )}
          {pas === 1 && <CampuriPersonale prefix="persoana." nom={nom} faraCnp />}
          {pas === 2 && <PasContract nom={nom} lunaDeLucru={lunaDeLucru} />}
          {pas === 3 && (
            <>
              <CampuriIncadrare prefix="incadrare." nom={nom} />
              <Nota>Încadrarea și salariul se aplică de la data angajării. Gradația se stabilește singură, după vechime.</Nota>
            </>
          )}
          {pas === 4 && (
            <>
              <CampuriVechime prefix="vechime." />
              <Nota>
                Vechimea în muncă adusă de la angajările de dinainte (din Revisal sau din adeverințe). Pentru cineva fără vechime,
                lăsați zero.
              </Nota>
            </>
          )}
          {pas === 5 && <PasSporuri nom={nom} />}
          {pas === 6 && <Rezumat nom={nom} gasita={gasita} deschide={deschide} />}

          <div className="flex flex-wrap gap-2 border-t pt-4">
            {pas > 0 && (
              <Button
                type="button"
                variant="outline"
                className="h-9"
                disabled={seSalveaza}
                onClick={() => deschide(pas === 2 && existenta ? 0 : pas - 1)}
              >
                Înapoi
              </Button>
            )}
            {!(pas === 0 && gasita && !cnpSchimbat) && (
              <Button type="submit" className="h-9" disabled={cautare.isPending || seSalveaza}>
                {pas === pasi.length - 1
                  ? seSalveaza
                    ? 'Se salvează…'
                    : 'Angajează'
                  : pas === 0 && cautare.isPending
                    ? 'Se verifică…'
                    : 'Continuă'}
              </Button>
            )}
            <Link to="/angajati" className="ml-auto inline-flex h-9 items-center px-2 text-sm text-muted-foreground hover:text-foreground focus-visible:underline">
              Renunță
            </Link>
          </div>
        </form>
      </FormProvider>

      <AlertDialog open={blocare.state === 'blocked'} onOpenChange={(deschis) => !deschis && blocare.reset?.()}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Ieșiți din angajare?</AlertDialogTitle>
            <AlertDialogDescription>Datele scrise până acum nu sunt salvate și se pierd.</AlertDialogDescription>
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

function PasCnp({ cautaAcum, gasita, laContractNou }: { cautaAcum: boolean; gasita: PersoanaGasita | null; laContractNou: (p: PersoanaGasita) => void }) {
  const form = useFormContext<Valori>()
  const eroare = form.formState.errors.persoana?.cnp?.message
  const activ = gasita?.contracte.some((c) => c.dataIncetare === null) ?? false

  return (
    <div className="space-y-5">
      <div className="max-w-xs">
        <Camp id="persoana-cnp" eticheta="CNP" eroare={eroare} explicatie="Data nașterii și sexul se iau din CNP.">
          <Input
            id="persoana-cnp"
            className="cifre h-9"
            inputMode="numeric"
            maxLength={13}
            autoFocus
            autoComplete="off"
            aria-invalid={!!eroare}
            disabled={cautaAcum}
            {...form.register('persoana.cnp')}
          />
        </Camp>
      </div>
      {gasita && (
        <div className="max-w-2xl space-y-3 border-l-2 border-primary pl-4">
          <p>
            Persoana există deja în spital: <span className="font-medium">{gasita.nume} {gasita.prenume}</span>.
          </p>
          <ul className="space-y-1 text-sm">
            {gasita.contracte.map((c) => (
              <li key={c.marca}>
                <Link to={`/angajati/${c.marca}`} className="font-medium text-primary underline-offset-4 hover:underline" target="_blank">
                  Marca {c.marca}
                </Link>
                {`, ${numeFelContract[c.fel].toLowerCase()}, din ${formatData(c.dataAngajare)}`}
                {c.dataIncetare ? `, plecat la ${formatData(c.dataIncetare)}` : ', activ'}
              </li>
            ))}
          </ul>
          <p className="text-sm text-muted-foreground">
            {activ
              ? 'Un contract nou pentru aceeași persoană înseamnă cumul de funcții: contribuțiile se calculează împreună, pe CNP.'
              : 'Toate contractele ei s-au încheiat; o reangajare înseamnă un contract nou, cu marcă nouă.'}{' '}
            Datele personale rămân cele din fișa ei.
          </p>
          <Button type="button" className="h-9" onClick={() => laContractNou(gasita)}>
            {activ ? 'Angajează pe încă un contract' : 'Angajează din nou'}
          </Button>
        </div>
      )}
    </div>
  )
}

function PasContract({ nom, lunaDeLucru }: { nom: Nomenclatoare; lunaDeLucru: string }) {
  const form = useFormContext<Valori>()
  const e = form.formState.errors
  return (
    <div className="space-y-6">
      <GrilaCampuri>
        <Camp id="dataAngajare" eticheta="Data angajării" eroare={e.dataAngajare?.message} explicatie={`Luna de lucru începe pe ${formatData(lunaDeLucru)}.`}>
          <InputData
            id="dataAngajare"
            className="h-9"
            aria-invalid={!!e.dataAngajare}
            {...form.register('dataAngajare', { required: 'Scrieți data angajării.', validate: esteData })}
          />
        </Camp>
        <Camp id="marca" eticheta="Marca" eroare={e.marca?.message} explicatie="Gol: următoarea marcă liberă.">
          <Input id="marca" className="cifre h-9" inputMode="numeric" aria-invalid={!!e.marca} {...form.register('marca')} />
        </Camp>
      </GrilaCampuri>
      <CampuriContract prefix="contract." nom={nom} />
    </div>
  )
}

function PasSporuri({ nom }: { nom: Nomenclatoare }) {
  const form = useFormContext<Valori>()
  const sporuri = useFieldArray({ control: form.control, name: 'sporuri' })
  const disponibile = nom.sporuri.filter((s) => s.fel !== 'DinProgramulVechi')

  if (disponibile.length === 0) {
    return (
      <Nota>
        Spitalul nu are încă sporuri în nomenclator. Spor de vechime nu trebuie adăugat: se calculează singur. Alte sporuri se
        pot acorda și mai târziu, din fișa angajatului.
      </Nota>
    )
  }
  return (
    <div className="space-y-4">
      <Nota>Sporul de vechime se calculează singur. Aici se adaugă celelalte sporuri, de la data angajării; datele se pot schimba apoi din fișă.</Nota>
      {sporuri.fields.length === 0 && <p className="text-sm">Niciun spor adăugat.</p>}
      {sporuri.fields.map((f, i) => (
        <RandSpor key={f.id} i={i} nom={nom} disponibile={disponibile} scoate={() => sporuri.remove(i)} />
      ))}
      <Button type="button" variant="outline" className="h-9" onClick={() => sporuri.append({ sporId: '', valoare: '' })}>
        <Plus />
        Adaugă un spor
      </Button>
    </div>
  )
}

function RandSpor({ i, nom, disponibile, scoate }: { i: number; nom: Nomenclatoare; disponibile: Nomenclatoare['sporuri']; scoate: () => void }) {
  const form = useFormContext<Valori>()
  const sporId = useWatch({ control: form.control, name: `sporuri.${i}.sporId` })
  const ales = nom.sporuri.find((s) => String(s.id) === sporId)
  const e = form.formState.errors.sporuri?.[i]
  const cuSuma = ales?.modCalcul === 'SumaFixa'
  return (
    <div className="grid items-start gap-3 border-t pt-3 sm:grid-cols-[2fr_1fr_auto]">
      <Camp
        id={`sporuri-${i}-sporId`}
        eticheta="Sporul"
        eroare={e?.sporId?.message}
        explicatie={ales && !cuSuma && ales.procent ? `${String(ales.procent).replace('.', ',')}% din salariu.` : undefined}
      >
        <Alegere
          id={`sporuri-${i}-sporId`}
          aria-invalid={!!e?.sporId}
          {...form.register(`sporuri.${i}.sporId`, {
            required: 'Alegeți sporul sau scoateți rândul.',
            onChange: (ev) => {
              const s = nom.sporuri.find((x) => String(x.id) === ev.target.value)
              if (s?.modCalcul === 'SumaFixa' && s.valoareImplicita) form.setValue(`sporuri.${i}.valoare`, String(s.valoareImplicita).replace('.', ','))
            },
          })}
        >
          <option value="">Alegeți sporul</option>
          {disponibile.map((s) => <option key={s.id} value={s.id}>{s.denumire}</option>)}
        </Alegere>
      </Camp>
      {cuSuma ? (
        <Camp id={`sporuri-${i}-valoare`} eticheta="Suma lunară (lei)" eroare={e?.valoare?.message}>
          <Input id={`sporuri-${i}-valoare`} className="cifre h-9" inputMode="decimal" aria-invalid={!!e?.valoare} {...form.register(`sporuri.${i}.valoare`)} />
        </Camp>
      ) : (
        <div />
      )}
      <Button type="button" variant="ghost" className="mt-6 h-9" aria-label={`Scoate sporul ${i + 1}`} onClick={scoate}>
        <Trash2 />
      </Button>
    </div>
  )
}

/** Tot ce se va salva, pe secțiuni; fiecare secțiune are legătura la pasul ei. */
function Rezumat({ nom, gasita, deschide }: { nom: Nomenclatoare; gasita: PersoanaGasita | null; deschide: (pas: number) => void }) {
  const v = useFormContext<Valori>().getValues()
  const p = v.persoana
  const inc = v.incadrare
  const vech = v.vechime
  const salariu = numar(inc.salariuTarifar)
  const regim = denumire(nom.regimuriLucru, Number(inc.regimLucruId))
  const sporuri = v.sporuri.map((s) => {
    const spor = nom.sporuri.find((x) => String(x.id) === s.sporId)
    return spor?.modCalcul === 'SumaFixa' ? `${spor.denumire}, ${formatLei(numar(s.valoare) ?? 0)} lei` : (spor?.denumire ?? '')
  })

  return (
    <div className="space-y-5">
      <dl className="grid gap-x-8 gap-y-5 sm:grid-cols-2">
        <Bloc titlu="Persoana" pas={v.persoanaExistenta ? 0 : 1} deschide={deschide}>
          {v.persoanaExistenta && gasita ? `${gasita.nume} ${gasita.prenume} (deja în spital)` : `${p.nume} ${p.prenume}`}
          <span className="cifre block text-muted-foreground">CNP {p.cnp}</span>
          {!v.persoanaExistenta && p.persoaneIntretinere.length > 0 && (
            <span className="block text-muted-foreground">
              {p.persoaneIntretinere.length === 1 ? 'O persoană' : `${p.persoaneIntretinere.length} persoane`} în întreținere
            </span>
          )}
        </Bloc>
        <Bloc titlu="Contract" pas={2} deschide={deschide}>
          {numeFelContract[v.contract.fel]}, {v.contract.temporar === 'da' ? 'pe perioadă determinată' : 'pe perioadă nedeterminată'}
          <span className="block text-muted-foreground">
            Angajat pe {formatData(v.dataAngajare)}, {v.marca ? `marca ${v.marca}` : 'marca următoare liberă'},{' '}
            {v.contract.locDeMuncaPrincipal === 'da' ? 'loc de muncă principal' : 'cumul'}
          </span>
          <span className="block text-muted-foreground">
            {v.contract.bancaId ? `${denumire(nom.banci.map((b) => ({ id: b.id, denumire: b.nume })), Number(v.contract.bancaId))}, cont ${v.contract.contBancar || 'nescris'}` : 'Plată fără bancă'}
          </span>
        </Bloc>
        <Bloc titlu="Încadrare și salariu" pas={3} deschide={deschide}>
          {denumire(nom.functii, Number(inc.functieId))}, {denumire(nom.locuriMunca, Number(inc.locMuncaId))}
          <span className="cifre block text-muted-foreground">
            {salariu ? `${formatLei(salariu)} lei` : ''}
            {regim && `, ${regim}`}
          </span>
          {numar(inc.salariuMartie2018) ? (
            <span className="cifre block text-muted-foreground">Salariul din martie 2018: {formatLei(numar(inc.salariuMartie2018) ?? 0)} lei</span>
          ) : null}
        </Bloc>
        <Bloc titlu="Vechime" pas={4} deschide={deschide}>
          <span className="cifre">
            {vech.ani} ani, {vech.luni} luni, {vech.zile} zile
          </span>
          <span className="block text-muted-foreground">la {vech.laData ? formatData(vech.laData) : 'data angajării'}</span>
        </Bloc>
        <Bloc titlu="Sporuri" pas={5} deschide={deschide}>
          {sporuri.length === 0 ? 'Doar sporul de vechime' : sporuri.map((s, i) => <span key={i} className="block">{s}</span>)}
        </Bloc>
      </dl>
      <Nota>La „Angajează” se verifică totul încă o dată; dacă ceva nu e în regulă, se deschide pasul cu problema.</Nota>
    </div>
  )
}

function Bloc({ titlu, pas, deschide, children }: { titlu: string; pas: number; deschide: (pas: number) => void; children: ReactNode }) {
  return (
    <div>
      <dt className="flex items-baseline justify-between gap-3 text-sm text-muted-foreground">
        {titlu}
        <button type="button" className="text-primary underline-offset-4 hover:underline focus-visible:underline" onClick={() => deschide(pas)}>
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
      <Link to="/angajati" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground">
        <ArrowLeft className="size-4" />
        Angajați
      </Link>
      {children}
    </div>
  )
}
