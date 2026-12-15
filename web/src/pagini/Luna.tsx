import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Search } from 'lucide-react'
import { type ReactNode, useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { toast } from 'sonner'
import { Camp } from '@/components/formular'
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
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { type AngajatInLista, type Nomenclatoare, type StareLuni, useAngajati, useLuna, useNomenclatoare } from '@/lib/angajati'
import { api, EroareApi } from '@/lib/api'
import { normalizeaza, numeLuna } from '@/lib/format'
import { type SumeLuna as SumeLunaDate, useLunaAngajat } from '@/lib/luna'
import { poateScrie, useEu } from '@/lib/sesiune'
import { cn } from '@/lib/utils'
import { Concedii } from './luna/Concedii'
import { ConcediiMedicale } from './luna/ConcediiMedicale'
import { Garzi } from './luna/Garzi'
import { Pontaj } from './luna/Pontaj'
import { PontajTuturor } from './luna/PontajTuturor'
import { Prime } from './luna/Prime'
import { Retineri } from './luna/Retineri'
import { SumeLuna } from './luna/SumeLuna'
import { AlegereLuna } from '@/components/data'

/**
 * Luna de lucru: în stânga angajații activi, în dreapta luna angajatului ales (pontaj, concedii, gărzi, prime,
 * rețineri). Angajatul și secțiunea stau în adresă, ca pagina să se poată reîncărca sau trimite.
 */
export function Luna() {
  const stare = useLuna()
  const nom = useNomenclatoare()
  const scrie = poateScrie(useEu().data)

  const eroare = stare.error ?? nom.error
  if (eroare) {
    return (
      <Ecran titlu="Luna de lucru">
        <p className="text-destructive">{eroare.message}</p>
        <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
      </Ecran>
    )
  }
  if (!stare.data || !nom.data) {
    return (
      <Ecran titlu="Luna de lucru">
        <div className="grid gap-6 lg:grid-cols-[16rem_minmax(0,1fr)]" aria-busy="true" aria-label="Se încarcă">
          <Skeleton className="h-96" />
          <Skeleton className="h-96" />
        </div>
      </Ecran>
    )
  }
  if (!stare.data.pornita) return <Pornire stare={stare.data} scrie={scrie} />
  return <Lucru lunaDeLucru={stare.data.lunaDeLucru} nom={nom.data} scrie={scrie} />
}

/** Luna nu e pornită: la un spital nou prima lună se pornește de aici; următoarele se deschid la închidere. */
function Pornire({ stare, scrie }: { stare: StareLuni; scrie: boolean }) {
  const [luna, setLuna] = useState(stare.lunaDeLucru.slice(0, 7))
  // Prima lună nu se mai schimbă după pornire, deci se cere confirmare (auditul, U8).
  const [confirmare, setConfirmare] = useState(false)
  const qc = useQueryClient()
  const pornire = useMutation({
    mutationFn: () => api.post('/api/spital/luna/pornire', { luna: `${luna}-01` }),
    onSuccess: async () => {
      await Promise.all([['luna'], ['rezumat'], ['angajati'], ['stat-de-plata'], ['inchidere']].map((k) => qc.invalidateQueries({ queryKey: k })))
      toast.success('Luna a fost pornită.')
    },
    onSettled: () => setConfirmare(false),
  })
  const numeAles = /^\d{4}-\d{2}$/.test(luna) ? numeLuna(`${luna}-01`) : luna
  const greseala = pornire.error instanceof EroareApi ? (pornire.error.campuri.luna?.join(' ') ?? pornire.error.message) : pornire.error?.message

  return (
    <Ecran titlu="Luna de lucru">
      <div className="max-w-xl space-y-4 rounded-lg border bg-card p-6">
        {stare.poatePorniPrimaLuna ? (
          <>
            <h2 className="text-lg">Prima lună a spitalului</h2>
            <p className="text-muted-foreground">
              Alegeți luna din care începeți salarizarea în program. Toți angajații activi primesc luna, cu salariul și vechimea din fișă.
            </p>
            {scrie ? (
              <form
                className="flex flex-wrap items-end gap-3"
                onSubmit={(e) => {
                  e.preventDefault()
                  if (luna) setConfirmare(true)
                }}
              >
                <Camp id="luna" eticheta="Luna" eroare={greseala}>
                  <AlegereLuna id="luna" valoare={luna} schimba={setLuna} invalid={!!greseala} />
                </Camp>
                <Button type="submit" className="h-9" disabled={pornire.isPending || !luna}>
                  {pornire.isPending ? 'Se pornește…' : 'Pornește luna'}
                </Button>
                <AlertDialog open={confirmare} onOpenChange={(d) => !d && !pornire.isPending && setConfirmare(false)}>
                  <AlertDialogContent>
                    <AlertDialogHeader>
                      <AlertDialogTitle>Porniți salarizarea din {numeAles}?</AlertDialogTitle>
                      <AlertDialogDescription>
                        Prima lună nu se mai poate schimba după pornire: toți angajații activi primesc luna {numeAles}, iar lunile
                        de dinainte nu se mai pot lucra în program. Verificați că e luna din care plătiți salariile cu programul nou.
                      </AlertDialogDescription>
                    </AlertDialogHeader>
                    <AlertDialogFooter>
                      <AlertDialogCancel disabled={pornire.isPending}>Înapoi</AlertDialogCancel>
                      <AlertDialogAction
                        disabled={pornire.isPending}
                        onClick={(e) => {
                          e.preventDefault()
                          pornire.mutate()
                        }}
                      >
                        {pornire.isPending ? 'Se pornește…' : `Pornesc ${numeAles}`}
                      </AlertDialogAction>
                    </AlertDialogFooter>
                  </AlertDialogContent>
                </AlertDialog>
              </form>
            ) : (
              <p className="text-sm">Luna o pornește salarizarea.</p>
            )}
          </>
        ) : (
          <>
            <h2 className="text-lg first-letter:uppercase">{numeLuna(stare.lunaDeLucru)} nu e deschisă</h2>
            <p className="text-muted-foreground">Luna următoare se deschide singură la închiderea lunii de dinainte.</p>
            <Link to="/inchidere" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Închiderea lunii</Link>
          </>
        )}
      </div>
    </Ecran>
  )
}

const sectiuni = [
  { cheie: 'pontaj', text: 'Pontaj' },
  { cheie: 'concedii', text: 'Concedii' },
  { cheie: 'medicale', text: 'Concedii medicale' },
  { cheie: 'garzi', text: 'Gărzi' },
  { cheie: 'prime', text: 'Prime' },
  { cheie: 'retineri', text: 'Rețineri' },
  { cheie: 'sume', text: 'Alte sume' },
] as const

function Lucru({ lunaDeLucru, nom, scrie }: { lunaDeLucru: string; nom: Nomenclatoare; scrie: boolean }) {
  const [parametri, setParametri] = useSearchParams()
  const marca = Number(parametri.get('marca')) || null
  const sectiune = parametri.get('sectiune') ?? 'pontaj'
  // Luna văzută pentru angajat: luna de lucru sau una trecută, aleasă în antet („?lunaAngajat=2026-08”; auditul, U9).
  const lunaVazuta = parametri.get('lunaAngajat')
  const cuLuna = (p: Record<string, string>) => (lunaVazuta ? { ...p, lunaAngajat: lunaVazuta } : p)
  const alege = (m: number) => setParametri(cuLuna({ marca: String(m), sectiune }), { replace: true })
  const tuturor = parametri.get('vedere') === 'pontaj'

  return (
    <Ecran titlu={numeLuna(lunaDeLucru)} subtitlu="Luna de lucru">
      <div role="group" aria-label="Cum se lucrează" className="inline-flex rounded-lg bg-muted p-[3px]">
        {[
          { text: 'Pe angajat', vedere: false },
          { text: 'Pontajul tuturor', vedere: true },
        ].map((o) => (
          <button
            key={o.text}
            type="button"
            aria-pressed={tuturor === o.vedere}
            onClick={() => setParametri(o.vedere ? { vedere: 'pontaj' } : marca ? { marca: String(marca), sectiune } : {})}
            className={cn(
              'h-7 rounded-md px-3 text-sm text-muted-foreground transition-colors hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring',
              tuturor === o.vedere && 'bg-card font-medium text-foreground shadow-sm',
            )}
          >
            {o.text}
          </button>
        ))}
      </div>
      {tuturor ? (
        <PontajTuturor luna={lunaDeLucru} scrie={scrie} />
      ) : (
      <div className="grid items-start gap-6 lg:grid-cols-[17rem_minmax(0,1fr)]">
        <ListaAngajati marca={marca} alege={alege} />
        {marca === null ? (
          <div className="rounded-lg border bg-card p-6 text-muted-foreground">
            Alegeți un angajat din listă ca să-i introduceți pontajul, concediile, gărzile, primele și reținerile din lună.
          </div>
        ) : (
          <LunaAngajatului
            key={marca}
            marca={marca}
            nom={nom}
            scrie={scrie}
            sectiune={sectiune}
            schimbaSectiunea={(s) => setParametri(cuLuna({ marca: String(marca), sectiune: s }), { replace: true })}
            lunaDeLucru={lunaDeLucru.slice(0, 7)}
            lunaVazuta={lunaVazuta}
            schimbaLuna={(l) =>
              setParametri(
                l && l !== lunaDeLucru.slice(0, 7) ? { marca: String(marca), sectiune, lunaAngajat: l } : { marca: String(marca), sectiune },
                { replace: true },
              )
            }
          />
        )}
      </div>
      )}
    </Ecran>
  )
}

/** Angajații activi în luna de lucru, cu căutare; săgețile sus/jos din căutare trec la angajatul următor. */
function ListaAngajati({ marca, alege }: { marca: number | null; alege: (marca: number) => void }) {
  const angajati = useAngajati(false)
  const [cauta, setCauta] = useState('')
  const filtru = normalizeaza(cauta).split(/\s+/).filter(Boolean)
  const lista = (angajati.data ?? []).filter((a) => {
    const t = normalizeaza(`${a.marca} ${a.nume} ${a.prenume} ${a.locMunca}`)
    return filtru.every((c) => t.includes(c))
  })
  const pozitie = lista.findIndex((a) => a.marca === marca)

  // Alt+↓ / Alt+↑, de oriunde din ecran (și din formularele angajatului): angajatul următor / de dinainte.
  useEffect(() => {
    const asculta = (e: KeyboardEvent) => {
      if (!e.altKey || e.ctrlKey || (e.key !== 'ArrowDown' && e.key !== 'ArrowUp') || lista.length === 0) return
      if (e.target instanceof HTMLSelectElement) return
      e.preventDefault()
      const urm = pozitie < 0 ? 0 : Math.min(lista.length - 1, Math.max(0, pozitie + (e.key === 'ArrowDown' ? 1 : -1)))
      alege(lista[urm].marca)
    }
    document.addEventListener('keydown', asculta)
    return () => document.removeEventListener('keydown', asculta)
  }, [lista, pozitie, alege])

  function taste(e: React.KeyboardEvent) {
    if (lista.length === 0) return
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      e.preventDefault()
      const urm = pozitie < 0 ? 0 : Math.min(lista.length - 1, Math.max(0, pozitie + (e.key === 'ArrowDown' ? 1 : -1)))
      alege(lista[urm].marca)
    } else if (e.key === 'Enter') {
      e.preventDefault()
      alege(lista[pozitie < 0 ? 0 : pozitie].marca)
    }
  }

  return (
    <nav aria-label="Angajații din lună" className="space-y-2 lg:sticky lg:top-4">
      <div className="relative">
        <Search className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" />
        <Input
          type="search"
          aria-label="Caută angajat"
          placeholder="Nume sau marcă…"
          className="h-9 pl-8"
          autoFocus
          value={cauta}
          onChange={(e) => setCauta(e.target.value)}
          onKeyDown={taste}
        />
      </div>
      <p className="px-1 text-xs text-muted-foreground">Săgețile sus și jos trec la angajatul următor; din formulare, Alt+↓ și Alt+↑.</p>
      <div className="max-h-56 overflow-y-auto rounded-lg border bg-card lg:max-h-[70vh]">
        {angajati.isPending ? (
          <div className="space-y-2 p-2">{Array.from({ length: 8 }, (_, i) => <Skeleton key={i} className="h-9" />)}</div>
        ) : angajati.isError ? (
          <p className="p-3 text-sm text-destructive">{angajati.error.message}</p>
        ) : lista.length === 0 ? (
          <p className="p-3 text-sm text-muted-foreground">{cauta ? `Niciun angajat nu se potrivește cu „${cauta}”.` : 'Niciun angajat activ în lună.'}</p>
        ) : (
          <ul>
            {lista.map((a) => (
              <RandAngajat key={a.marca} a={a} ales={a.marca === marca} alege={alege} />
            ))}
          </ul>
        )}
      </div>
    </nav>
  )
}

function RandAngajat({ a, ales, alege }: { a: AngajatInLista; ales: boolean; alege: (marca: number) => void }) {
  return (
    <li>
      <button
        type="button"
        aria-current={ales ? 'true' : undefined}
        onClick={() => alege(a.marca)}
        ref={(el) => {
          if (ales) el?.scrollIntoView({ block: 'nearest' })
        }}
        className={cn(
          'flex w-full flex-col items-start gap-0.5 border-b px-3 py-2 text-left text-sm transition-colors last:border-b-0 hover:bg-muted focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring',
          ales && 'bg-accent hover:bg-accent',
        )}
      >
        <span className={cn(ales && 'font-medium')}>
          {a.nume} {a.prenume}
        </span>
        <span className="cifre text-xs text-muted-foreground">
          Marca {a.marca}, {a.locMunca}
        </span>
      </button>
    </li>
  )
}

function LunaAngajatului({
  marca,
  nom,
  scrie,
  sectiune,
  schimbaSectiunea,
  lunaDeLucru,
  lunaVazuta,
  schimbaLuna,
}: {
  marca: number
  nom: Nomenclatoare
  scrie: boolean
  sectiune: string
  schimbaSectiunea: (s: string) => void
  lunaDeLucru: string
  lunaVazuta: string | null
  schimbaLuna: (luna: string) => void
}) {
  const luna = useLunaAngajat(marca, lunaVazuta)
  if (luna.isError) {
    const lipsa = luna.error instanceof EroareApi && (luna.error.status === 400 || luna.error.status === 404)
    return (
      <div className="space-y-3 rounded-lg border bg-card p-6">
        <p className="text-destructive">{lipsa ? `Marca ${marca} nu există.` : luna.error.message}</p>
        {!lipsa && <Button variant="outline" className="h-9" onClick={() => void luna.refetch()}>Încearcă din nou</Button>}
      </div>
    )
  }
  if (!luna.data) {
    return (
      <div className="space-y-3" aria-busy="true" aria-label="Se încarcă luna angajatului">
        <Skeleton className="h-8 w-64" />
        <Skeleton className="h-72" />
      </div>
    )
  }
  const l = luna.data
  const poateModifica = scrie && l.modificabila
  const numar = (n: number) => (n > 0 ? ` (${n})` : '')
  const etichete: Record<string, string> = {
    pontaj: 'Pontaj',
    concedii: `Concedii${numar(l.concedii.length)}`,
    medicale: `Concedii medicale${numar(l.concediiMedicale.length)}`,
    garzi: `Gărzi${numar(l.garzi.length)}`,
    prime: `Prime${numar(l.prime.length)}`,
    retineri: `Rețineri${numar(l.retineri.length)}`,
    sume: `Alte sume${l.sume && sumeScrise(l.sume) > 0 ? ` (${sumeScrise(l.sume)})` : ''}`,
  }

  return (
    <section className="min-w-0 space-y-4" aria-label={`Luna angajatului ${l.nume}`}>
      <header className="flex flex-wrap items-baseline justify-between gap-3">
        <div>
          <h2 className="text-2xl">{l.nume}</h2>
          <p className="cifre text-sm text-muted-foreground">Marca {l.marca}</p>
        </div>
        <div className="flex flex-wrap items-end gap-4">
          <Camp id="luna-angajat" eticheta="Luna">
            <AlegereLuna id="luna-angajat" valoare={lunaVazuta ?? lunaDeLucru} schimba={schimbaLuna} />
          </Camp>
          <Link to={`/angajati/${l.marca}`} className="pb-2 text-sm text-primary underline-offset-4 hover:underline focus-visible:underline">
            Fișa angajatului
          </Link>
        </div>
      </header>
      {lunaVazuta && lunaVazuta !== lunaDeLucru && (
        <p className="text-sm">
          Vedeți {numeLuna(`${lunaVazuta}-01`)}, nu luna de lucru.{' '}
          <button type="button" className="text-primary underline-offset-4 hover:underline" onClick={() => schimbaLuna(lunaDeLucru)}>
            Înapoi la {numeLuna(`${lunaDeLucru}-01`)}
          </button>
        </p>
      )}
      {!l.modificabila && <p className="text-sm text-muted-foreground">Luna e închisă: datele se pot doar citi.</p>}
      <Tabs value={sectiune} onValueChange={(v) => schimbaSectiunea(String(v))} className="gap-4">
        <TabsList className="flex-wrap justify-start group-data-horizontal/tabs:h-auto">
          {sectiuni.map((s) => (
            <TabsTrigger key={s.cheie} value={s.cheie} className="flex-none">{etichete[s.cheie]}</TabsTrigger>
          ))}
        </TabsList>
        <Panou>
          <TabsContent value="pontaj"><Pontaj l={l} poateModifica={poateModifica} /></TabsContent>
          <TabsContent value="concedii"><Concedii l={l} nom={nom} poateModifica={poateModifica} /></TabsContent>
          <TabsContent value="medicale"><ConcediiMedicale l={l} nom={nom} poateModifica={poateModifica} /></TabsContent>
          <TabsContent value="garzi"><Garzi l={l} nom={nom} poateModifica={poateModifica} /></TabsContent>
          <TabsContent value="prime"><Prime l={l} nom={nom} poateModifica={poateModifica} /></TabsContent>
          <TabsContent value="retineri"><Retineri l={l} nom={nom} poateModifica={poateModifica} /></TabsContent>
          <TabsContent value="sume"><SumeLuna l={l} poateModifica={poateModifica} /></TabsContent>
        </Panou>
      </Tabs>
    </section>
  )
}

/** Câte sume sunt scrise (pentru eticheta secțiunii). */
function sumeScrise(s: SumeLunaDate) {
  const { normaHranaManuala, normaHrana: _n, areBursa: _b, ...sume } = s
  return Object.values(sume).filter((v) => v !== 0).length + (normaHranaManuala ? 1 : 0)
}

function Panou({ children }: { children: ReactNode }) {
  return <div className="rounded-lg border bg-card p-5">{children}</div>
}

function Ecran({ titlu, subtitlu, children }: { titlu: string; subtitlu?: string; children: ReactNode }) {
  return (
    <div className="mx-auto max-w-7xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl first-letter:uppercase">{titlu}</h1>
        {subtitlu && <p className="text-muted-foreground">{subtitlu}</p>}
      </header>
      {children}
    </div>
  )
}
