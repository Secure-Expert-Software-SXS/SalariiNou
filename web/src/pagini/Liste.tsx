import { Download } from 'lucide-react'
import { Fragment, useState, type ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Alegere, Camp } from '@/components/formular'
import { Button, buttonVariants } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { descarca } from '@/lib/api'
import { formatDataOra, formatLei, formatNumar, numeLuna } from '@/lib/format'
import { parametriLista, useLista, useTipuriListe, type AlegereLista, type ColoanaLista, type RandLista } from '@/lib/liste'
import { cn } from '@/lib/utils'

/**
 * Listele lunare (centralizatorul reținerilor, al sporurilor …) pe o lună calculată: alegerea listei, a lunii, a locului
 * de muncă și a formei (detaliată sau centralizată) stau în adresă (?lista=retineri&luna=2026-09&loc=…&fel=centralizat).
 */
export function Liste() {
  const [parametri, setParametri] = useSearchParams()
  const tipuri = useTipuriListe().data
  const cod = parametri.get('lista') ?? tipuri?.[0]?.cod
  const tip = tipuri?.find((t) => t.cod === cod)
  const aleasa = parametri.get('luna')
  const alegere: AlegereLista = {
    cod: cod ?? '',
    luna: aleasa && /^\d{4}-\d{2}$/.test(aleasa) ? `${aleasa}-01` : undefined,
    loc: parametri.get('loc') ?? undefined,
    sursa: parametri.get('sursa') ?? undefined,
    centralizat: !!tip?.centralizat && parametri.get('fel') === 'centralizat',
  }
  const lista = useLista(alegere)

  const schimba = (cheie: 'lista' | 'luna' | 'loc' | 'sursa' | 'fel', valoare: string) => {
    const p = new URLSearchParams(parametri)
    if (valoare) p.set(cheie, cheie === 'luna' ? valoare.slice(0, 7) : valoare)
    else p.delete(cheie)
    // Listele din sume au doar lunile calculate, cele de personal orice lună: la trecerea dintre ele, luna se alege din nou.
    if (cheie === 'lista' && tipuri?.find((t) => t.cod === valoare)?.dinCalcul !== tip?.dinCalcul) p.delete('luna')
    setParametri(p, { replace: true })
  }

  const alegeri = (
    <Camp id="lista" eticheta="Lista">
      <Alegere id="lista" className="w-72" value={cod ?? ''} onChange={(e) => schimba('lista', e.target.value)}>
        {tipuri?.map((t) => <option key={t.cod} value={t.cod}>{t.denumire}</option>)}
      </Alegere>
    </Camp>
  )

  if (lista.error && tipuri) {
    return (
      <Ecran>
        <div className="flex flex-wrap items-end gap-4">{alegeri}</div>
        <p className="text-destructive">{lista.error.message}</p>
        <div className="flex flex-wrap gap-2">
          {(alegere.luna || alegere.loc || alegere.sursa) && (
            <Link to={`/liste?lista=${cod}`} className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Tot spitalul, ultima lună calculată</Link>
          )}
          <Link to="/calcul" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Calculul lunii</Link>
        </div>
      </Ecran>
    )
  }
  if (!lista.data || !tipuri) {
    return (
      <Ecran>
        <div className="space-y-4" aria-busy="true" aria-label="Se pregătește lista">
          <Skeleton className="h-10 w-full max-w-3xl" />
          <Skeleton className="h-[28rem] max-w-4xl" />
        </div>
      </Ecran>
    )
  }

  const d = lista.data
  const l = d.lista
  return (
    <Ecran subtitlu={`${numeLuna(l.luna)}, ${l.filtru.charAt(0).toLowerCase()}${l.filtru.slice(1)}`}>
      <div className="flex flex-wrap items-end gap-4">
        {alegeri}
        <Camp id="luna" eticheta="Luna">
          <Alegere id="luna" className="w-44" value={l.luna} onChange={(e) => schimba('luna', e.target.value)}>
            {d.luni.map((x) => <option key={x} value={x}>{numeLuna(x)}</option>)}
          </Alegere>
        </Camp>
        <Camp id="loc" eticheta="Locul de muncă">
          <Alegere id="loc" className="w-60" value={alegere.loc ?? ''} onChange={(e) => schimba('loc', e.target.value)}>
            <option value="">Toate</option>
            {d.locuriMunca.map((x) => <option key={x} value={x}>{x}</option>)}
          </Alegere>
        </Camp>
        {d.surseFinantare.length > 0 && (
          <Camp id="sursa" eticheta="Sursa de finanțare">
            <Alegere id="sursa" className="w-52" value={alegere.sursa ?? ''} onChange={(e) => schimba('sursa', e.target.value)}>
              <option value="">Toate</option>
              {d.surseFinantare.map((x) => <option key={x} value={x}>{x}</option>)}
            </Alegere>
          </Camp>
        )}
        {tip?.centralizat && (
          <Camp id="fel" eticheta="Forma">
            <Alegere id="fel" className="w-56" value={alegere.centralizat ? 'centralizat' : ''} onChange={(e) => schimba('fel', e.target.value)}>
              <option value="">Cu angajații fiecăruia</option>
              <option value="centralizat">Doar totalurile pe feluri</option>
            </Alegere>
          </Camp>
        )}
        <Documente alegere={{ ...alegere, luna: l.luna }} />
      </div>
      <p className="text-sm text-muted-foreground">
        {tipuri.find((t) => t.cod === l.cod)?.descriere}
        {l.dataCalcul && <> Din calculul făcut pe <span className="cifre">{formatDataOra(l.dataCalcul)}</span>.</>}
        {lista.isFetching && ' Se actualizează…'}
      </p>

      {l.grupe.every((g) => g.randuri.length === 0) ? (
        <p className="rounded-lg border bg-card p-6 text-center text-muted-foreground">Nu e nimic de arătat pentru această alegere.</p>
      ) : (
        // Până vine lista nouă, cea de dinainte rămâne pe ecran, estompată, ca să nu fie luată drept cea aleasă.
        <div
          aria-busy={lista.isPlaceholderData || undefined}
          className={cn('overflow-hidden rounded-lg border bg-card transition-opacity', l.coloane.length <= 12 && 'max-w-5xl', lista.isPlaceholderData && 'opacity-40')}
        >
          <Table lunga containerClassName="max-h-[calc(100svh-19rem)]" aria-label={l.titlu}>
            <TableHeader>
              <TableRow className="hover:bg-transparent">
                {l.coloane.map((c, i) => (
                  <TableHead key={i} className={cn(c.tip !== 'Text' && 'text-right', ingusta(c) && 'px-1 text-center', c.umbrita && 'bg-muted', c.latime > 100 && 'whitespace-normal')}>{c.titlu}</TableHead>
                ))}
              </TableRow>
            </TableHeader>
            <TableBody>
              {l.grupe.map((g, i) => (
                <Fragment key={i}>
                  {g.titlu && (
                    <TableRow className="bg-secondary hover:bg-secondary">
                      <TableCell colSpan={l.coloane.length} className="pt-3 font-heading font-semibold">{g.titlu}</TableCell>
                    </TableRow>
                  )}
                  {g.randuri.map((r, j) => <Rand key={j} coloane={l.coloane} r={r} />)}
                  {g.total && <Rand coloane={l.coloane} r={g.total} total />}
                </Fragment>
              ))}
            </TableBody>
            {l.totalGeneral && (
              <TableFooter>
                <Rand coloane={l.coloane} r={l.totalGeneral} total />
              </TableFooter>
            )}
          </Table>
        </div>
      )}
    </Ecran>
  )
}

function valoare(c: ColoanaLista, v: string | number | null): string {
  if (v === null) return ''
  if (typeof v === 'string') return v
  if (c.tip === 'Lei') return formatLei(v)
  if (c.tip === 'Cod') return String(v)
  return formatNumar(v)
}

/** O coloană îngustă (o zi din foaia de prezență). */
const ingusta = (c: ColoanaLista) => c.latime < 6

function Rand({ coloane, r, total }: { coloane: ColoanaLista[]; r: RandLista; total?: boolean }) {
  return (
    <TableRow className={cn(total && 'font-semibold')}>
      {coloane.map((c, i) => (
        <TableCell
          key={i}
          className={cn(
            'align-top',
            c.tip === 'Text' ? (coloane.length > 12 ? 'whitespace-nowrap' : cn('whitespace-pre-line', c.latime > 100 && 'min-w-[20rem] max-w-[30rem]')) : 'cifre text-right',
            c.tip === 'Cod' && 'text-muted-foreground',
            ingusta(c) && 'px-1 text-center text-xs',
            c.umbrita && 'bg-muted',
          )}
        >
          {valoare(c, r.valori[i])}
        </TableCell>
      ))}
    </TableRow>
  )
}

/** Lista aleasă, în PDF și în Excel. */
function Documente({ alegere }: { alegere: AlegereLista }) {
  const [lucreaza, setLucreaza] = useState<string | null>(null)
  const [eroare, setEroare] = useState<string | null>(null)
  const fisiere: [string, string][] = [
    ['pdf', 'Lista în PDF'],
    ['excel', 'În Excel'],
  ]
  return (
    <div className="ml-auto flex flex-col items-end gap-1">
      <div role="group" aria-label="Lista tipărită" className="flex flex-wrap gap-2">
        {fisiere.map(([cale, text]) => (
          <Button key={cale} variant="outline" className="h-9" disabled={lucreaza !== null}
            onClick={async () => {
              setEroare(null)
              setLucreaza(cale)
              try {
                await descarca(`/api/spital/luna/liste/${alegere.cod}/${cale}${parametriLista(alegere)}`)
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

function Ecran({ subtitlu, children }: { subtitlu?: string; children: ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-5">
      <header className="space-y-1">
        <h1 className="text-3xl">Liste lunare</h1>
        {subtitlu && <p className="text-muted-foreground first-letter:uppercase">{subtitlu}</p>}
      </header>
      {children}
    </div>
  )
}
