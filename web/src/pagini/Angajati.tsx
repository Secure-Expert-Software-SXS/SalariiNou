import {
  type SortingState,
  columnFilteringFeature,
  createColumnHelper,
  createFilteredRowModel,
  createSortedRowModel,
  globalFilteringFeature,
  rowSortingFeature,
  sortFn_basic,
  tableFeatures,
  useTable,
} from '@tanstack/react-table'
import { useQuery } from '@tanstack/react-query'
import { ArrowDown, ArrowUp, Scale, Search, TrendingUp, UserPlus } from 'lucide-react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { Badge } from '@/components/ui/badge'
import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { type AltContract, type AngajatInLista, numeFelContract, useAngajati } from '@/lib/angajati'
import { api, EroareApi } from '@/lib/api'
import { formatData, normalizeaza } from '@/lib/format'
import { poateScrie, useEu } from '@/lib/sesiune'
import { laSageti } from '@/lib/tastatura'
import { cn } from '@/lib/utils'

// Căutarea: toate cuvintele scrise apar în marcă, nume, funcție sau loc (fără diacritice, fără majuscule).
function cautare(row: { original: AngajatInLista }, _coloana: string, filtru: string): boolean {
  const a = row.original
  const text = normalizeaza(`${a.marca} ${a.nume} ${a.prenume} ${a.functie} ${a.locMunca}`)
  return normalizeaza(filtru).split(/\s+/).every((cuvant) => text.includes(cuvant))
}

const caracteristici = tableFeatures({
  columnFilteringFeature,
  globalFilteringFeature,
  rowSortingFeature,
  filteredRowModel: createFilteredRowModel(),
  sortedRowModel: createSortedRowModel(),
  sortFns: { basic: sortFn_basic },
})

const h = createColumnHelper<typeof caracteristici, AngajatInLista>()
const coloane = h.columns([
  h.accessor('marca', { header: 'Marcă' }),
  h.accessor((a) => `${a.nume} ${a.prenume}`, {
    id: 'nume',
    header: 'Nume și prenume',
    cell: ({ row }) => (
      <Link to={`/angajati/${row.original.marca}`} className="font-medium hover:underline focus-visible:underline">
        {row.original.nume} {row.original.prenume}
      </Link>
    ),
    sortFn: (a, b) => a.getValue<string>('nume').localeCompare(b.getValue<string>('nume'), 'ro'),
  }),
  h.accessor('functie', { header: 'Funcția', sortFn: (a, b) => a.original.functie.localeCompare(b.original.functie, 'ro') }),
  h.accessor('locMunca', { header: 'Locul de muncă', sortFn: (a, b) => a.original.locMunca.localeCompare(b.original.locMunca, 'ro') }),
  h.accessor((a) => numeFelContract[a.fel], { id: 'fel', header: 'Contract' }),
  h.accessor('dataAngajare', { header: 'Angajat la', cell: ({ getValue }) => formatData(getValue()), sortUndefined: 'last' }),
  h.accessor('dataIncetare', {
    header: 'Plecat la',
    cell: ({ getValue }) => {
      const d = getValue()
      return d ? <Badge variant="secondary" className="cifre">{formatData(d)}</Badge> : null
    },
    sortUndefined: 'last',
  }),
])

const numerice = new Set(['marca', 'dataAngajare', 'dataIncetare'])
const faraDate: AngajatInLista[] = []

/** Lista angajaților: căutare după nume, marcă, funcție sau loc de muncă; filtrul și ordinea stau în adresă. */
export function Angajati() {
  const [parametri, setParametri] = useSearchParams()
  const cauta = parametri.get('cauta') ?? ''
  const toti = parametri.get('toti') === '1'
  const ordine = parametri.get('ordine') ?? 'marca'
  const sorting: SortingState = [{ id: ordine.replace(/^-/, ''), desc: ordine.startsWith('-') }]

  const eu = useEu()
  const angajati = useAngajati(toti)
  const navigheaza = useNavigate()

  function schimba(cheie: string, valoare: string | null) {
    setParametri(
      (p) => {
        if (valoare) p.set(cheie, valoare)
        else p.delete(cheie)
        return p
      },
      { replace: true },
    )
  }

  const date = angajati.data ?? faraDate
  const tabel = useTable({
    features: caracteristici,
    data: date,
    columns: coloane,
    state: { sorting, globalFilter: cauta },
    onSortingChange: (s) => {
      const nou = typeof s === 'function' ? s(sorting) : s
      schimba('ordine', nou[0] ? `${nou[0].desc ? '-' : ''}${nou[0].id}` : null)
    },
    onGlobalFilterChange: () => {},
    globalFilterFn: cautare,
    // O singură coloană participă: filtrul se uită oricum la tot rândul.
    getColumnCanGlobalFilter: (c) => c.id === 'marca',
  })
  const randuri = tabel.getRowModel().rows
  // Un CNP întreg în căutare (13 cifre) se caută la server: lista nu are CNP-urile (auditul, U9). Doar rolurile care
  // văd CNP-urile pot căuta după el; căutarea se trece în jurnalul accesului.
  const cnp = /^\d{13}$/.test(cauta.trim()) && poateScrie(eu.data) ? cauta.trim() : null
  const dupaCnp = useQuery({
    queryKey: ['cauta-cnp', cnp],
    enabled: cnp !== null,
    queryFn: () =>
      api.post<{ persoana: { nume: string; prenume: string; contracte: AltContract[] } | null }>('/api/spital/persoane/cauta-cnp', { cnp }),
  })

  return (
    <div className="mx-auto max-w-7xl space-y-5">
      <header className="flex flex-wrap items-end justify-between gap-4">
        <div className="space-y-1">
          <h1 className="text-3xl">Angajați</h1>
          <p className="text-muted-foreground">
            {angajati.data
              ? `${randuri.length === date.length ? date.length : `${randuri.length} din ${date.length}`} ${toti ? 'contracte, inclusiv cei plecați' : 'activi în luna de lucru'}`
              : ' '}
          </p>
        </div>
        {poateScrie(eu.data) && (
          <div className="flex flex-wrap justify-end gap-2">
            <Link to="/angajati/incadrare" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>
              <Scale />
              Verificarea încadrării
            </Link>
            <Link to="/angajati/indexare" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>
              <TrendingUp />
              Indexare salarii
            </Link>
            <Link to="/angajati/nou" className={buttonVariants({ className: 'h-9' })}>
              <UserPlus />
              Angajează
            </Link>
          </div>
        )}
      </header>

      <div className="flex flex-wrap items-center gap-3">
        <div className="relative w-full max-w-sm">
          <Search className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            type="search"
            aria-label="Caută angajat"
            placeholder="Caută după nume, marcă, funcție, CNP…"
            className="h-9 pl-8"
            autoFocus
            value={cauta}
            onChange={(e) => schimba('cauta', e.target.value || null)}
            onKeyDown={(e) => {
              // Enter cu un singur rezultat (sau un CNP cu un singur contract) deschide direct fișa; săgeata în jos trece în listă.
              const contracte = dupaCnp.data?.persoana?.contracte ?? []
              if (e.key === 'Enter' && randuri.length === 1) navigheaza(`/angajati/${randuri[0].original.marca}`)
              else if (e.key === 'Enter' && cnp && randuri.length === 0 && contracte.length === 1) navigheaza(`/angajati/${contracte[0].marca}`)
              if (e.key === 'ArrowDown') {
                e.preventDefault()
                document.querySelector<HTMLElement>('[data-rand]')?.focus()
              }
            }}
          />
        </div>
        <div role="group" aria-label="Ce angajați se văd" className="inline-flex rounded-lg bg-muted p-[3px]">
          {[
            { text: 'Activi', valoare: false },
            { text: 'Toți, cu cei plecați', valoare: true },
          ].map((o) => (
            <button
              key={o.text}
              type="button"
              aria-pressed={toti === o.valoare}
              onClick={() => schimba('toti', o.valoare ? '1' : null)}
              className={cn(
                'h-7 rounded-md px-3 text-sm text-muted-foreground transition-colors hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring',
                toti === o.valoare && 'bg-card font-medium text-foreground shadow-sm',
              )}
            >
              {o.text}
            </button>
          ))}
        </div>
      </div>

      {angajati.isError ? (
        <div className="rounded-lg border bg-card p-6">
          <p className="text-destructive">{angajati.error.message}</p>
          <Button variant="outline" className="mt-4" onClick={() => void angajati.refetch()}>Încearcă din nou</Button>
        </div>
      ) : angajati.isPending ? (
        <div className="space-y-2 rounded-lg border bg-card p-4" aria-busy="true" aria-label="Se încarcă lista">
          {Array.from({ length: 8 }, (_, i) => <Skeleton key={i} className="h-7" />)}
        </div>
      ) : date.length === 0 ? (
        <div className="max-w-xl space-y-3 rounded-lg border bg-card p-6">
          <h2 className="text-lg">{toti ? 'Spitalul nu are încă angajați' : 'Niciun angajat activ în luna de lucru'}</h2>
          <p className="text-muted-foreground">Angajații adăugați apar aici, cu funcția și locul de muncă.</p>
          {poateScrie(eu.data) && <Link to="/angajati/nou" className={buttonVariants()}>Angajează primul angajat</Link>}
        </div>
      ) : (
        <div className="overflow-hidden rounded-lg border bg-card">
          <Table lunga>
            <TableHeader className="bg-muted/60">
              {tabel.getHeaderGroups().map((g) => (
                <TableRow key={g.id}>
                  {g.headers.map((antet) => {
                    const sortare = antet.column.getIsSorted()
                    return (
                      <TableHead
                        key={antet.id}
                        aria-sort={sortare === 'asc' ? 'ascending' : sortare === 'desc' ? 'descending' : 'none'}
                        className={cn(numerice.has(antet.column.id) && 'text-right')}
                      >
                        <button
                          type="button"
                          onClick={antet.column.getToggleSortingHandler()}
                          className="inline-flex items-center gap-1 rounded-sm font-medium hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
                        >
                          <tabel.FlexRender header={antet} />
                          {sortare === 'asc' && <ArrowUp className="size-3.5" aria-hidden />}
                          {sortare === 'desc' && <ArrowDown className="size-3.5" aria-hidden />}
                        </button>
                      </TableHead>
                    )
                  })}
                </TableRow>
              ))}
            </TableHeader>
            <TableBody onKeyDown={laSageti}>
              {randuri.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={coloane.length} className="py-8 text-center text-muted-foreground">
                    {cnp && dupaCnp.data?.persoana ? (
                      <span className="mr-1 text-foreground">
                        CNP-ul e al lui {dupaCnp.data.persoana.nume} {dupaCnp.data.persoana.prenume}:{' '}
                        {dupaCnp.data.persoana.contracte.map((c, i) => (
                          <span key={c.marca}>
                            {i > 0 && ', '}
                            <Link to={`/angajati/${c.marca}`} className="text-primary underline-offset-4 hover:underline">
                              marca {c.marca}
                            </Link>
                            {c.dataIncetare && ` (plecat la ${formatData(c.dataIncetare)})`}
                          </span>
                        ))}
                        .
                      </span>
                    ) : cnp && dupaCnp.isFetching ? (
                      'Se caută CNP-ul… '
                    ) : cnp && dupaCnp.isError ? (
                      <>{dupaCnp.error instanceof EroareApi ? (dupaCnp.error.campuri.cnp?.join(' ') ?? dupaCnp.error.message) : dupaCnp.error.message}{' '}</>
                    ) : cnp && dupaCnp.data ? (
                      <>Niciun angajat nu are CNP-ul {cnp}.{' '}</>
                    ) : (
                      <>Niciun angajat nu se potrivește cu „{cauta}”.{' '}</>
                    )}
                    <button type="button" className="text-primary underline-offset-4 hover:underline" onClick={() => schimba('cauta', null)}>
                      Arată toată lista
                    </button>
                  </TableCell>
                </TableRow>
              ) : (
                randuri.map((r) => (
                  <TableRow
                    key={r.id}
                    data-rand
                    tabIndex={0}
                    className="cursor-pointer focus-visible:bg-accent focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring"
                    onClick={() => navigheaza(`/angajati/${r.original.marca}`)}
                  >
                    {r.getAllCells().map((c) => (
                      <TableCell key={c.id} className={cn(numerice.has(c.column.id) && 'cifre text-right')}>
                        <tabel.FlexRender cell={c} />
                      </TableCell>
                    ))}
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </div>
      )}
    </div>
  )
}
