import { Download } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Alegere, Camp } from '@/components/formular'
import { Button, buttonVariants } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { descarca } from '@/lib/api'
import { formatDataOra, formatLei, numeLuna } from '@/lib/format'
import { parametriRecapitulatie, useRecapitulatie, type AlegereRecapitulatie, type RandRecapitulatie } from '@/lib/recapitulatie'
import { cn } from '@/lib/utils'

/**
 * Recapitulația salariilor pe o lună calculată: veniturile pe feluri, contribuțiile, impozitul și reținerile, totalul de
 * plată și contribuțiile spitalului. Pentru tot spitalul, un loc de muncă sau o sursă de finanțare; alegerile stau în
 * adresă (?luna=2026-09&loc=…&sursa=…).
 */
export function Recapitulatie() {
  const [parametri, setParametri] = useSearchParams()
  const aleasa = parametri.get('luna')
  const alegere: AlegereRecapitulatie = {
    luna: aleasa && /^\d{4}-\d{2}$/.test(aleasa) ? `${aleasa}-01` : undefined,
    loc: parametri.get('loc') ?? undefined,
    sursa: parametri.get('sursa') ?? undefined,
  }
  const rec = useRecapitulatie(alegere)

  const schimba = (cheie: 'luna' | 'loc' | 'sursa', valoare: string) => {
    const p = new URLSearchParams(parametri)
    if (valoare) p.set(cheie, cheie === 'luna' ? valoare.slice(0, 7) : valoare)
    else p.delete(cheie)
    setParametri(p, { replace: true })
  }

  if (rec.error) {
    return (
      <Ecran>
        <p className="text-destructive">{rec.error.message}</p>
        <div className="flex flex-wrap gap-2">
          {parametri.size > 0 && (
            <Link to="/recapitulatie" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Tot spitalul, ultima lună calculată</Link>
          )}
          <Link to="/calcul" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Calculul lunii</Link>
        </div>
      </Ecran>
    )
  }
  if (!rec.data) {
    return (
      <Ecran>
        <div className="space-y-4" aria-busy="true" aria-label="Se pregătește recapitulația">
          <Skeleton className="h-10 w-full max-w-2xl" />
          <Skeleton className="h-[32rem] max-w-3xl" />
        </div>
      </Ecran>
    )
  }

  const d = rec.data
  const r = d.recapitulatie
  return (
    <Ecran subtitlu={`${numeLuna(r.luna)}, ${r.filtru.charAt(0).toLowerCase()}${r.filtru.slice(1)}`}>
      <div className="flex flex-wrap items-end gap-4">
        <Camp id="luna" eticheta="Luna">
          <Alegere id="luna" className="w-48" value={r.luna} onChange={(e) => schimba('luna', e.target.value)}>
            {d.luniCalculate.map((l) => <option key={l} value={l}>{numeLuna(l)}</option>)}
          </Alegere>
        </Camp>
        <Camp id="loc" eticheta="Locul de muncă">
          <Alegere id="loc" className="w-64" value={alegere.loc ?? ''} onChange={(e) => schimba('loc', e.target.value)}>
            <option value="">Toate</option>
            {d.locuriMunca.map((l) => <option key={l} value={l}>{l}</option>)}
          </Alegere>
        </Camp>
        {d.surseFinantare.length > 0 && (
          <Camp id="sursa" eticheta="Sursa de finanțare">
            <Alegere id="sursa" className="w-56" value={alegere.sursa ?? ''} onChange={(e) => schimba('sursa', e.target.value)}>
              <option value="">Toate</option>
              {d.surseFinantare.map((s) => <option key={s} value={s}>{s}</option>)}
            </Alegere>
          </Camp>
        )}
        <Documente alegere={{ ...alegere, luna: r.luna }} />
      </div>
      <p className="text-sm text-muted-foreground">
        Din calculul făcut pe <span className="cifre">{formatDataOra(r.dataCalcul)}</span>.
        {rec.isFetching && ' Se actualizează…'}
      </p>

      <Table containerClassName="max-w-3xl rounded-lg border" aria-label="Recapitulația salariilor">
        <TableHeader>
          <TableRow className="hover:bg-transparent">
            <TableHead className="w-12">Nr.</TableHead>
            <TableHead>Explicații</TableHead>
            <TableHead className="text-right">Lei</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {r.randuri.map((x, i) => <Rand key={i} r={x} />)}
        </TableBody>
      </Table>
    </Ecran>
  )
}

function Rand({ r }: { r: RandRecapitulatie }) {
  if (r.suma === null) {
    return (
      <TableRow className="bg-secondary hover:bg-secondary">
        <TableCell colSpan={3} className="pt-4 font-heading text-base font-semibold">{r.explicatie}</TableCell>
      </TableRow>
    )
  }
  return (
    <TableRow className={cn(r.total && 'font-semibold')}>
      <TableCell className="cifre text-muted-foreground">{r.nr}</TableCell>
      <TableCell className={cn('whitespace-normal', r.detaliu && 'pl-8 text-muted-foreground')}>{r.explicatie}</TableCell>
      <TableCell className={cn('cifre text-right', r.detaliu && 'text-muted-foreground')}>
        {r.numar ? r.suma : formatLei(r.suma)}
      </TableCell>
    </TableRow>
  )
}

/** Recapitulația aleasă, în PDF (cu semnăturile statului) și în Excel. */
function Documente({ alegere }: { alegere: AlegereRecapitulatie }) {
  const [lucreaza, setLucreaza] = useState<string | null>(null)
  const [eroare, setEroare] = useState<string | null>(null)
  const fisiere: [string, string][] = [
    ['pdf', 'Recapitulația în PDF'],
    ['excel', 'În Excel'],
  ]
  return (
    <div className="ml-auto flex flex-col items-end gap-1">
      <div role="group" aria-label="Recapitulația tipărită" className="flex flex-wrap gap-2">
        {fisiere.map(([cale, text]) => (
          <Button key={cale} variant="outline" className="h-9" disabled={lucreaza !== null}
            onClick={async () => {
              setEroare(null)
              setLucreaza(cale)
              try {
                await descarca(`/api/spital/luna/recapitulatie/${cale}${parametriRecapitulatie(alegere)}`)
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
        <h1 className="text-3xl">Recapitulație</h1>
        {subtitlu && <p className="text-muted-foreground first-letter:uppercase">{subtitlu}</p>}
      </header>
      {children}
    </div>
  )
}
