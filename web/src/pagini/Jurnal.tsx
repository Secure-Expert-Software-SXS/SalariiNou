import { useInfiniteQuery } from '@tanstack/react-query'
import { ArrowRight } from 'lucide-react'
import { Link, useSearchParams } from 'react-router'
import { InputData } from '@/components/data'
import { Alegere, Camp } from '@/components/formular'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { api } from '@/lib/api'
import { formatDataOra } from '@/lib/format'

// Jurnalul modificărilor: cine a schimbat ce și când, cu valorile de dinainte și de după. Se scrie singur la fiecare
// salvare și nu se poate modifica; aici doar se citește, cu filtre (perioada, cine, ce, angajatul).

interface CampModificat {
  camp: string
  inainte: string | null
  dupa: string | null
}

interface RandJurnal {
  id: number
  data: string
  utilizator: string
  ce: string
  operatie: string
  marca: number | null
  angajat: string | null
  /** Ce rând anume, când nu e al unui angajat: ziua din calendar, numele setării. */
  detaliu: string | null
  campuri: CampModificat[]
}

interface PaginaJurnal {
  randuri: RandJurnal[]
  maiSunt: boolean
  utilizatori: string[]
  categorii: { cod: string; denumire: string }[]
}

const filtre = ['deLa', 'panaLa', 'utilizator', 'ce', 'marca'] as const
const esteZi = (v: string) => /^\d{4}-\d{2}-\d{2}$/.test(v)

export function Jurnal() {
  const [parametri, setParametri] = useSearchParams()
  const f = Object.fromEntries(filtre.map((k) => [k, parametri.get(k) ?? ''])) as Record<(typeof filtre)[number], string>
  const cerere = new URLSearchParams(Object.entries(f).filter(([, v]) => v !== ''))

  const jurnal = useInfiniteQuery({
    queryKey: ['jurnal', cerere.toString()],
    queryFn: ({ pageParam }) => {
      const q = new URLSearchParams(cerere)
      if (pageParam) q.set('inainte', String(pageParam))
      return api.get<PaginaJurnal>(`/api/spital/jurnal?${q}`)
    },
    initialPageParam: 0,
    getNextPageParam: (p) => (p.maiSunt ? p.randuri.at(-1)?.id : undefined),
  })

  function schimba(k: (typeof filtre)[number], v: string) {
    const urm = new URLSearchParams(parametri)
    if (v) urm.set(k, v)
    else urm.delete(k)
    setParametri(urm, { replace: true })
  }

  const prima = jurnal.data?.pages[0]
  const randuri = jurnal.data?.pages.flatMap((p) => p.randuri) ?? []
  const filtrat = filtre.some((k) => f[k] !== '')

  return (
    <div className="mx-auto max-w-6xl space-y-5">
      <header className="space-y-1">
        <h1 className="text-3xl">Jurnalul modificărilor</h1>
        <p className="text-muted-foreground">Cine a schimbat ce și când; cea mai nouă modificare e prima</p>
      </header>

      <div className="flex flex-wrap items-end gap-3">
        <Camp id="jurnal-de-la" eticheta="De la">
          <InputData id="jurnal-de-la" className="h-9 w-36" value={f.deLa} onChange={async (e) => { if (e.target.value === '' || esteZi(e.target.value)) schimba('deLa', e.target.value) }} />
        </Camp>
        <Camp id="jurnal-pana-la" eticheta="Până la">
          <InputData id="jurnal-pana-la" className="h-9 w-36" value={f.panaLa} onChange={async (e) => { if (e.target.value === '' || esteZi(e.target.value)) schimba('panaLa', e.target.value) }} />
        </Camp>
        <Camp id="jurnal-cine" eticheta="Cine">
          <Alegere id="jurnal-cine" className="w-60" value={f.utilizator} onChange={(e) => schimba('utilizator', e.target.value)}>
            <option value="">Toți</option>
            {prima?.utilizatori.map((u) => <option key={u} value={u}>{u}</option>)}
          </Alegere>
        </Camp>
        <Camp id="jurnal-ce" eticheta="Ce s-a schimbat">
          <Alegere id="jurnal-ce" className="w-60" value={f.ce} onChange={(e) => schimba('ce', e.target.value)}>
            <option value="">Orice</option>
            {prima?.categorii.map((c) => <option key={c.cod} value={c.cod}>{c.denumire}</option>)}
          </Alegere>
        </Camp>
        <Camp id="jurnal-marca" eticheta="Marca">
          <Input id="jurnal-marca" className="cifre h-9 w-24" inputMode="numeric" value={f.marca} onChange={(e) => schimba('marca', e.target.value.replace(/\D/g, ''))} />
        </Camp>
        {filtrat && (
          <Button variant="ghost" className="h-9" onClick={() => setParametri({}, { replace: true })}>Fără filtre</Button>
        )}
      </div>

      {jurnal.isError ? (
        <p className="text-destructive" role="alert">{jurnal.error.message}</p>
      ) : !jurnal.data ? (
        <Skeleton className="h-96" aria-label="Se încarcă jurnalul" />
      ) : randuri.length === 0 ? (
        <p className="rounded-lg border bg-card p-6 text-center text-muted-foreground">
          {filtrat ? 'Nicio modificare nu se potrivește filtrelor.' : 'Nicio modificare încă.'}
        </p>
      ) : (
        <>
          <div className="overflow-hidden rounded-lg border bg-card">
            <Table lunga containerClassName="max-h-[calc(100svh-20rem)]" className="table-fixed">
              <TableHeader>
                <TableRow className="hover:bg-transparent">
                  <TableHead className="w-40">Când</TableHead>
                  <TableHead className="w-48">Cine</TableHead>
                  <TableHead className="w-64">Ce</TableHead>
                  <TableHead>Ce s-a schimbat</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {randuri.map((r) => (
                  <TableRow key={r.id} className="align-top">
                    <TableCell className="cifre py-2 whitespace-nowrap">{formatDataOra(r.data)}</TableCell>
                    <TableCell className="max-w-48 truncate py-2" title={r.utilizator}>{r.utilizator}</TableCell>
                    <TableCell className="py-2 whitespace-normal">
                      <div className="font-medium">{r.ce}</div>
                      <div className="text-muted-foreground">{r.operatie}</div>
                      {r.detaliu && <div className="first-letter:uppercase">{r.detaliu}</div>}
                      {r.marca !== null && (
                        <Link to={`/angajati/${r.marca}`} className="text-primary underline-offset-4 hover:underline">
                          <span className="cifre">{r.marca}</span> {r.angajat}
                        </Link>
                      )}
                    </TableCell>
                    <TableCell className="py-2 whitespace-normal">
                      <Campuri r={r} />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
          <div className="flex items-center gap-3">
            <span className="text-sm text-muted-foreground">
              {randuri.length === 1 ? 'O modificare' : `${randuri.length} modificări`}
              {jurnal.hasNextPage ? ', mai sunt și altele mai vechi.' : '.'}
            </span>
            {jurnal.hasNextPage && (
              <Button variant="outline" className="h-9" disabled={jurnal.isFetchingNextPage} onClick={() => void jurnal.fetchNextPage()}>
                {jurnal.isFetchingNextPage ? 'Se încarcă…' : 'Arată mai vechi'}
              </Button>
            )}
          </div>
        </>
      )}
    </div>
  )
}

function Campuri({ r }: { r: RandJurnal }) {
  if (r.campuri.length === 0) return <span className="text-muted-foreground">—</span>
  const adaugare = r.campuri.every((c) => c.inainte === null)
  const stergere = r.campuri.every((c) => c.dupa === null)
  return (
    <dl className="grid grid-cols-[minmax(8rem,max-content)_1fr] gap-x-4 gap-y-0.5">
      {r.campuri.map((c) => (
        <div key={c.camp} className="contents">
          <dt className="text-muted-foreground">{c.camp}</dt>
          <dd className="min-w-0 break-words">
            {adaugare ? (
              c.dupa
            ) : stergere ? (
              <s className="text-muted-foreground">{c.inainte}</s>
            ) : c.inainte === c.dupa ? (
              <span className="text-muted-foreground">{c.dupa}</span>
            ) : (
              <span className="inline-flex flex-wrap items-center gap-1.5">
                <span className="text-muted-foreground">{c.inainte || 'gol'}</span>
                <ArrowRight className="size-3.5 text-muted-foreground" aria-label="devine" />
                <span className="font-medium">{c.dupa || 'gol'}</span>
              </span>
            )}
          </dd>
        </div>
      ))}
    </dl>
  )
}
