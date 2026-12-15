import { useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import { InputData } from '@/components/data'
import { Camp } from '@/components/formular'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { api } from '@/lib/api'
import { formatDataOra } from '@/lib/format'

// Jurnalul accesului: cine a intrat în program (și cine a încercat fără să reușească), cine a deschis fișele angajaților și
// cine a descărcat fișiere cu date personale. Se scrie singur și se păstrează 12 luni; aici doar se citește.

interface IntrareAcces {
  data: string
  utilizator: string
  spital: string
  adresa: string
  actiune: string
  detalii: string
}

const filtre = ['deLa', 'panaLa', 'utilizator'] as const
const esteZi = (v: string) => /^\d{4}-\d{2}-\d{2}$/.test(v)

/** Pagina administratorului spitalului (accesările din spitalul lui). */
export function JurnalAcces() {
  return (
    <div className="mx-auto max-w-6xl space-y-5">
      <header className="space-y-1">
        <h1 className="text-3xl">Jurnalul accesului</h1>
        <p className="text-muted-foreground">
          Cine a intrat în program, cine a deschis fișele angajaților și cine a descărcat fișiere cu date personale; ultimele 12 luni
        </p>
      </header>
      <ListaAcces cale="/api/spital/jurnal-acces" />
    </div>
  )
}

/** Lista accesărilor, cu filtre în adresa paginii. `cale` = adresa din API (a spitalului sau a super-adminului). */
export function ListaAcces({ cale }: { cale: string }) {
  const [parametri, setParametri] = useSearchParams()
  const f = Object.fromEntries(filtre.map((k) => [k, parametri.get(k) ?? ''])) as Record<(typeof filtre)[number], string>
  const cerere = new URLSearchParams(Object.entries(f).filter(([, v]) => v !== ''))
  const separator = cale.includes('?') ? '&' : '?'
  const lista = useQuery({
    queryKey: ['jurnal-acces', cale, cerere.toString()],
    queryFn: () => api.get<IntrareAcces[]>(`${cale}${cerere.size ? separator + cerere.toString() : ''}`),
  })

  function schimba(k: (typeof filtre)[number], v: string) {
    const urm = new URLSearchParams(parametri)
    if (v) urm.set(k, v)
    else urm.delete(k)
    setParametri(urm, { replace: true })
  }
  const filtrat = filtre.some((k) => f[k] !== '')

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end gap-3">
        <Camp id="acces-de-la" eticheta="De la">
          <InputData id="acces-de-la" className="h-9 w-36" value={f.deLa} onChange={async (e) => { if (e.target.value === '' || esteZi(e.target.value)) schimba('deLa', e.target.value) }} />
        </Camp>
        <Camp id="acces-pana-la" eticheta="Până la">
          <InputData id="acces-pana-la" className="h-9 w-36" value={f.panaLa} onChange={async (e) => { if (e.target.value === '' || esteZi(e.target.value)) schimba('panaLa', e.target.value) }} />
        </Camp>
        <Camp id="acces-cine" eticheta="Cine">
          <Input id="acces-cine" className="h-9 w-60" placeholder="o parte din adresă" value={f.utilizator} onChange={(e) => schimba('utilizator', e.target.value)} />
        </Camp>
        {filtrat && (
          <Button variant="ghost" className="h-9" onClick={() => setParametri({}, { replace: true })}>Fără filtre</Button>
        )}
      </div>

      {lista.isError ? (
        <p className="text-destructive" role="alert">{lista.error.message}</p>
      ) : !lista.data ? (
        <Skeleton className="h-96" aria-label="Se încarcă jurnalul accesului" />
      ) : lista.data.length === 0 ? (
        <p className="rounded-lg border bg-card p-6 text-center text-muted-foreground">
          {filtrat ? 'Nicio intrare nu se potrivește filtrelor.' : 'Nicio intrare încă.'}
        </p>
      ) : (
        <>
          <div className="overflow-hidden rounded-lg border bg-card">
            <Table lunga containerClassName="max-h-[calc(100svh-20rem)]" className="table-fixed">
              <TableHeader>
                <TableRow className="hover:bg-transparent">
                  <TableHead className="w-40">Când</TableHead>
                  <TableHead className="w-60">Cine</TableHead>
                  <TableHead className="w-48">Ce</TableHead>
                  <TableHead>Amănunte</TableHead>
                  <TableHead className="w-36">De la adresa</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {lista.data.map((r, i) => (
                  <TableRow key={i} className={r.actiune === 'Logare nereușită' ? 'align-top text-destructive' : 'align-top'}>
                    <TableCell className="cifre py-2 whitespace-nowrap">{formatDataOra(r.data)}</TableCell>
                    <TableCell className="max-w-60 truncate py-2" title={r.utilizator}>{r.utilizator || '—'}</TableCell>
                    <TableCell className="py-2">{r.actiune}</TableCell>
                    <TableCell className="py-2 whitespace-normal break-words">{r.detalii || '—'}</TableCell>
                    <TableCell className="cifre truncate py-2" title={r.adresa}>{r.adresa}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
          <p className="text-sm text-muted-foreground">
            {lista.data.length === 1 ? 'O intrare' : `${lista.data.length} intrări`}
            {lista.data.length >= 1000 ? ' (cele mai noi 1.000; restrângeți perioada pentru altele).' : '.'}
          </p>
        </>
      )}
    </div>
  )
}
