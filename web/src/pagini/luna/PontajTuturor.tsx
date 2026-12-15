import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Search } from 'lucide-react'
import { type KeyboardEvent, memo, useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router'
import { toast } from 'sonner'
import { Alegere, Camp } from '@/components/formular'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { api, EroareApi } from '@/lib/api'
import { marcheazaSalvat, useNesalvat } from '@/lib/nesalvat'
import { formatData, formatNumar, normalizeaza } from '@/lib/format'
import { numar } from '@/lib/formular'
import { cn } from '@/lib/utils'

// Pontajul tuturor angajaților unei luni, ca într-o foaie de calcul: un rând pe angajat (sau pe partea de lună, când
// salariul se schimbă în timpul ei), o coloană pentru fiecare fel de ore. Se scriu doar excepțiile; zilele lucrate
// normal vin din calendar, iar concediile și gărzile din secțiunile lor.

type Camp = 'oreNoapte' | 'ore150' | 'ore200' | 'ore300' | 'oreDuble' | 'zileRepaos' | 'zileAbsente' | 'zileAbsenteNemotivate' | 'zileNelucrate' | 'orePenalizare'

const coloane: { camp: Camp; antet: string; titlu: string }[] = [
  { camp: 'oreNoapte', antet: 'Ore noapte', titlu: 'Ore de noapte' },
  { camp: 'ore150', antet: 'Supl. 150%', titlu: 'Ore suplimentare plătite cu 150%' },
  { camp: 'ore200', antet: 'Supl. 200%', titlu: 'Ore suplimentare plătite cu 200%' },
  { camp: 'ore300', antet: 'Supl. 300%', titlu: 'Ore suplimentare plătite cu 300%' },
  { camp: 'oreDuble', antet: 'Ore dublu', titlu: 'Ore plătite dublu' },
  { camp: 'zileRepaos', antet: 'Zile repaus', titlu: 'Zile de repaus lucrate (OUG 63/2023)' },
  { camp: 'zileAbsente', antet: 'Zile absente', titlu: 'Zile absente (motivate și nemotivate)' },
  { camp: 'zileAbsenteNemotivate', antet: 'Abs. nemotiv.', titlu: 'Zile de absență nemotivată' },
  { camp: 'zileNelucrate', antet: 'Zile nelucr.', titlu: 'Zile nelucrate' },
  { camp: 'orePenalizare', antet: 'Ore penaliz.', titlu: 'Ore de penalizare' },
]

interface RandPontaj extends Record<Camp, number> {
  marca: number
  nume: string
  locMunca: string
  deLa: string
  panaLa: string
  parteDinLuna: boolean
}

interface PontajLunii {
  luna: string
  modificabila: boolean
  zileLucratoare: number
  sarbatori: string[]
  randuri: RandPontaj[]
}

type Scrise = Partial<Record<Camp, string>>
type Greseli = Partial<Record<Camp, string>>

/** Câte rânduri se desenează deodată: la ~1.100 de angajați foaia apare repede și se completează pe bucăți (auditul, U7). */
const BUCATA = 150

const cheie = (r: RandPontaj) => `${r.marca}-${r.deLa}`
const text = (n: number) => (n ? String(n).replace('.', ',') : '')
/** Celula are ceva scris care nu e număr (goală înseamnă 0). */
const gresit = (t: string) => t.trim() !== '' && numar(t) === null

export function PontajTuturor({ luna, scrie }: { luna: string; scrie: boolean }) {
  const pontaj = useQuery({ queryKey: ['pontaj', luna], queryFn: () => api.get<PontajLunii>(`/api/spital/luna/pontaj?luna=${luna}`) })
  if (pontaj.isError) return <p className="text-destructive">{pontaj.error.message}</p>
  if (!pontaj.data) return <Skeleton className="h-96" aria-label="Se încarcă pontajul" />
  return <Foaie key={pontaj.dataUpdatedAt} p={pontaj.data} scrie={scrie && pontaj.data.modificabila} />
}

function Foaie({ p, scrie }: { p: PontajLunii; scrie: boolean }) {
  const qc = useQueryClient()
  // Ce s-a tastat și nu s-a salvat încă: rândul (marca și partea lunii) → câmpul → textul.
  const [scrise, setScrise] = useState<Record<string, Scrise>>({})
  // Greșelile trimise de server: pe rând și celulă, plus lista de deasupra foii, cu marca și numele.
  const [greseli, setGreseli] = useState<Record<string, Greseli>>({})
  const [listaGreseli, setListaGreseli] = useState<string[]>([])
  const [loc, setLoc] = useState('')
  const [cauta, setCauta] = useState('')

  const locuri = useMemo(() => [...new Set(p.randuri.map((r) => r.locMunca).filter(Boolean))].sort((a, b) => a.localeCompare(b, 'ro')), [p.randuri])
  const filtru = normalizeaza(cauta).split(/\s+/).filter(Boolean)
  const randuri = p.randuri.filter((r) => (!loc || r.locMunca === loc) && filtru.every((c) => normalizeaza(`${r.marca} ${r.nume}`).includes(c)))
  // Rândurile se desenează pe bucăți, câte BUCATA, până apar toate.
  const [desenate, setDesenate] = useState(BUCATA)
  useEffect(() => {
    if (desenate >= randuri.length) return
    const t = setTimeout(() => setDesenate((n) => n + BUCATA), 30)
    return () => clearTimeout(t)
  }, [desenate, randuri.length])

  const valoare = (r: RandPontaj, c: Camp) => scrise[cheie(r)]?.[c] ?? text(r[c])
  const modificat = (r: RandPontaj, c: Camp) => {
    const s = scrise[cheie(r)]?.[c]
    return s !== undefined && (numar(s) ?? 0) !== r[c]
  }
  const deSalvat = p.randuri.filter((r) => coloane.some(({ camp }) => modificat(r, camp)))
  const randuriGresite = p.randuri.filter((r) => coloane.some(({ camp }) => gresit(valoare(r, camp))))
  const gresite = randuriGresite.length

  const salvare = useMutation({
    mutationFn: () =>
      api.put<PontajLunii>('/api/spital/luna/pontaj', {
        luna: p.luna,
        randuri: deSalvat.map((r) => ({
          marca: r.marca,
          deLa: r.deLa,
          panaLa: r.panaLa,
          ...Object.fromEntries(coloane.map(({ camp }) => [camp, numar(valoare(r, camp)) ?? 0])),
        })),
      }),
    onSuccess: async () => {
      marcheazaSalvat(idNesalvat)
      setScrise({})
      setGreseli({})
      setListaGreseli([])
      await Promise.all([['pontaj'], ['luna-angajat'], ['stat-de-plata'], ['verificare-luna'], ['inchidere'], ['rezumat']].map((k) => qc.invalidateQueries({ queryKey: k })))
      toast.success('Pontajul a fost salvat.')
    },
    onError: (e) => {
      if (!(e instanceof EroareApi)) return
      // „randuri[2].oreNoapte” → celula rândului al treilea dintre cele trimise; în listă, cu marca și numele.
      const g: Record<string, Greseli> = {}
      const lista: string[] = []
      for (const [k, mesaje] of Object.entries(e.campuri)) {
        const m = /^randuri\[(\d+)\]\.(\w+)$/i.exec(k)
        const r = m ? deSalvat[Number(m[1])] : undefined
        if (r) {
          const camp = `${m![2].charAt(0).toLowerCase()}${m![2].slice(1)}` as Camp
          // Serverul pune deja „Marca 18: ” în față; aici marca vine cu numele, deci nu se mai repetă.
          const mesaj = mesaje.map((t) => t.replace(/^Marca \d+: /, '')).join(' ')
          g[cheie(r)] = { ...g[cheie(r)], [camp]: mesaj }
          const coloana = coloane.find((c) => c.camp === camp)?.titlu
          lista.push(`Marca ${r.marca}, ${r.nume}${coloana ? ` (${coloana.toLowerCase()})` : ''}: ${mesaj}`)
        } else {
          lista.push(mesaje.join(' '))
        }
      }
      setGreseli(g)
      setListaGreseli(lista.length > 0 ? lista : [e.message])
    },
  })

  // Pontajul scris și nesalvat cere confirmare la ieșire (întrebarea comună, `GardaNesalvate`).
  const idNesalvat = useNesalvat(deSalvat.length > 0)

  // Aceeași funcție la fiecare desenare, ca rândurile neatinse să nu se mai deseneze (memo).
  const scrie_ = useCallback((r: RandPontaj, c: Camp, v: string) => {
    setScrise((s) => ({ ...s, [cheie(r)]: { ...s[cheie(r)], [c]: v } }))
  }, [])

  // Ca în Excel: Enter și ↓ trec la rândul următor, pe aceeași coloană; ↑ și Shift+Enter la cel de dinainte;
  // ← și → trec la celula vecină când cursorul e la capătul textului. Ctrl+S salvează (regula comună a formularelor).
  function taste(e: KeyboardEvent<HTMLTableSectionElement>) {
    const t = e.target as HTMLInputElement
    const celula = t.dataset.celula
    if (!celula) return
    const [i, j] = celula.split(',').map(Number)
    const mergi = (ri: number, cj: number) => {
      const urm = e.currentTarget.querySelector<HTMLInputElement>(`[data-celula="${ri},${cj}"]`)
      if (!urm) return false
      e.preventDefault()
      urm.focus()
      urm.select()
      return true
    }
    if ((e.key === 'Enter' && !e.shiftKey) || e.key === 'ArrowDown') {
      // Pe ultimul rând Enter rămâne pe loc (nu salvează din greșeală).
      if (!mergi(i + 1, j) && e.key === 'Enter') e.preventDefault()
    } else if ((e.key === 'Enter' && e.shiftKey) || e.key === 'ArrowUp') {
      if (!mergi(i - 1, j)) e.preventDefault()
    } else if (e.key === 'ArrowLeft' && t.selectionStart === 0 && (t.selectionEnd === 0 || t.selectionEnd === t.value.length)) {
      // Cu textul celulei selectat (ca la intrarea în celulă) sau cu cursorul la început, săgeata trece la celula vecină.
      mergi(i, j - 1)
    } else if (e.key === 'ArrowRight' && t.selectionEnd === t.value.length && (t.selectionStart === 0 || t.selectionStart === t.value.length)) {
      mergi(i, j + 1)
    } else if (e.key === 'Escape' && scrise[cheie(randuri[i])]?.[coloane[j].camp] !== undefined) {
      // Esc anulează ce s-a scris în celulă.
      e.preventDefault()
      const r = randuri[i]
      setScrise((s) => {
        const rand = { ...s[cheie(r)] }
        delete rand[coloane[j].camp]
        return { ...s, [cheie(r)]: rand }
      })
    }
  }

  const total = (c: Camp) => randuri.reduce((s, r) => s + (numar(valoare(r, c)) ?? 0), 0)

  return (
    <form
      className="space-y-4"
      noValidate
      onSubmit={(e) => {
        e.preventDefault()
        if (deSalvat.length > 0 && gresite === 0 && !salvare.isPending) salvare.mutate()
      }}
    >
      <p className="max-w-prose text-sm text-muted-foreground">
        Se scriu doar orele în plus și absențele; zilele lucrate normal vin din calendar ({p.zileLucratoare} zile lucrătoare
        {p.sarbatori.length > 0 && <>, fără sărbătorile din {p.sarbatori.map((d) => formatData(d).slice(0, 5)).join(', ')}</>}), iar
        concediile și gărzile din secțiunile lor. Enter sau săgețile trec de la o celulă la alta, ca în Excel; Ctrl+S salvează.
      </p>

      <div className="flex flex-wrap items-end gap-3">
        <Camp id="pontaj-loc" eticheta="Locul de muncă">
          <Alegere id="pontaj-loc" className="w-64" value={loc} onChange={(e) => setLoc(e.target.value)}>
            <option value="">Toate</option>
            {locuri.map((l) => <option key={l} value={l}>{l}</option>)}
          </Alegere>
        </Camp>
        <div className="relative w-64">
          <Search className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            type="search"
            aria-label="Caută angajat"
            placeholder="Nume sau marcă…"
            className="h-9 pl-8"
            value={cauta}
            onChange={(e) => setCauta(e.target.value)}
            onKeyDown={(e) => {
              // Enter în căutare nu salvează pontajul: duce în prima celulă a primului angajat găsit (auditul, U7).
              if (e.key !== 'Enter') return
              e.preventDefault()
              const prima = document.querySelector<HTMLInputElement>('[data-celula="0,0"]')
              prima?.focus()
              prima?.select()
            }}
          />
        </div>
        {scrie && (
          <div className="ml-auto flex items-center gap-3">
            <span className="text-sm text-muted-foreground" aria-live="polite">
              {gresite > 0
                ? `${gresite === 1 ? 'Un rând are' : `${gresite} rânduri au`} o valoare care nu e număr (marca ${randuriGresite
                    .slice(0, 5)
                    .map((r) => r.marca)
                    .join(', ')}${gresite > 5 ? ' …' : ''}).`
                : deSalvat.length === 0
                  ? 'Nimic de salvat.'
                  : deSalvat.length === 1 ? 'Un rând modificat.' : `${deSalvat.length} rânduri modificate.`}
            </span>
            <Button type="button" variant="outline" className="h-9" disabled={deSalvat.length === 0 || salvare.isPending}
              onClick={() => { setScrise({}); setGreseli({}); setListaGreseli([]) }}>
              Renunță
            </Button>
            <Button type="submit" className="h-9" title="Ctrl+S" disabled={deSalvat.length === 0 || gresite > 0 || salvare.isPending}>
              {salvare.isPending ? 'Se salvează…' : 'Salvează pontajul'}
            </Button>
          </div>
        )}
      </div>

      {listaGreseli.length > 0 && (
        <ul className="list-disc space-y-1 rounded-lg border border-destructive/40 bg-card p-3 pl-7 text-sm text-destructive" role="alert">
          {listaGreseli.map((m, i) => <li key={i}>{m}</li>)}
        </ul>
      )}

      <div className="overflow-hidden rounded-lg border bg-card">
        <Table lunga containerClassName="max-h-[calc(100svh-19rem)]" className="text-[13px]">
          <TableHeader>
            <TableRow className="hover:bg-transparent">
              <TableHead className="left-0 z-20 w-14 text-right">Marca</TableHead>
              <TableHead className="left-14 z-20 min-w-44">Numele</TableHead>
              {coloane.map((c) => (
                <TableHead key={c.camp} title={c.titlu} className="h-auto w-16 px-1.5 py-1.5 text-right leading-tight whitespace-normal">{c.antet}</TableHead>
              ))}
            </TableRow>
          </TableHeader>
          <TableBody onKeyDown={taste}>
            {randuri.slice(0, desenate).map((r, i) => (
              <RandFoaie
                key={cheie(r)}
                r={r}
                i={i}
                scrise={scrise[cheie(r)]}
                greseli={greseli[cheie(r)]}
                scrie={scrie}
                laScriere={scrie_}
              />
            ))}
            {desenate < randuri.length && (
              <TableRow className="hover:bg-transparent">
                <TableCell colSpan={coloane.length + 2} className="py-3 text-center text-muted-foreground">Se încarcă restul angajaților…</TableCell>
              </TableRow>
            )}
            {randuri.length === 0 && (
              <TableRow className="hover:bg-transparent">
                <TableCell colSpan={coloane.length + 2} className="py-6 text-center text-muted-foreground">
                  {p.randuri.length === 0 ? 'Niciun angajat activ în lună.' : 'Niciun angajat nu se potrivește căutării.'}
                </TableCell>
              </TableRow>
            )}
          </TableBody>
          <TableFooter>
            <TableRow>
              <TableCell />
              <TableCell className="font-semibold">Total ({randuri.length} {randuri.length === 1 ? 'rând' : 'rânduri'})</TableCell>
              {coloane.map((c) => (
                <TableCell key={c.camp} className="cifre px-3 text-right font-semibold">{formatNumar(total(c.camp)) === '0' ? '' : formatNumar(total(c.camp))}</TableCell>
              ))}
            </TableRow>
          </TableFooter>
        </Table>
      </div>
    </form>
  )
}

/** Un rând al foii; se desenează din nou doar când i se schimbă datele (la 1.100 de rânduri contează la fiecare tastă). */
const RandFoaie = memo(function RandFoaie({
  r,
  i,
  scrise,
  greseli,
  scrie,
  laScriere,
}: {
  r: RandPontaj
  i: number
  scrise: Scrise | undefined
  greseli: Greseli | undefined
  scrie: boolean
  laScriere: (r: RandPontaj, c: Camp, v: string) => void
}) {
  return (
    <TableRow className="group">
      <TableCell className="cifre sticky left-0 bg-card py-0 text-right group-hover:bg-muted">{r.marca}</TableCell>
      <TableCell className="sticky left-14 bg-card py-1 group-hover:bg-muted">
        <Link to={`/luna?marca=${r.marca}&sectiune=pontaj`} className="rounded-sm font-medium outline-none hover:underline focus-visible:ring-3 focus-visible:ring-ring/50" tabIndex={-1}>
          {r.nume}
        </Link>
        {r.parteDinLuna && (
          <span className="ml-2 text-xs text-muted-foreground">
            {formatData(r.deLa).slice(0, 5)}–{formatData(r.panaLa).slice(0, 5)}
          </span>
        )}
      </TableCell>
      {coloane.map((c, j) => {
        const scris = scrise?.[c.camp]
        const v = scris ?? text(r[c.camp])
        const greseala = greseli?.[c.camp] ?? (gresit(v) ? 'Scrieți un număr.' : undefined)
        return (
          <TableCell key={c.camp} className="p-0.5">
            <input
              data-celula={`${i},${j}`}
              aria-label={`${c.titlu}, ${r.nume}`}
              aria-invalid={!!greseala}
              title={greseala}
              inputMode="decimal"
              autoComplete="off"
              readOnly={!scrie}
              value={v}
              onChange={(e) => laScriere(r, c.camp, e.target.value)}
              onFocus={(e) => e.target.select()}
              className={cn(
                'cifre h-8 w-full min-w-14 rounded-md border border-transparent bg-transparent px-2 text-right outline-none hover:border-input focus:border-ring focus:bg-card focus:ring-2 focus:ring-ring/40',
                scris !== undefined && (numar(scris) ?? 0) !== r[c.camp] && 'bg-accent',
                greseala && 'border-destructive bg-destructive/10',
              )}
            />
          </TableCell>
        )
      })}
    </TableRow>
  )
})
