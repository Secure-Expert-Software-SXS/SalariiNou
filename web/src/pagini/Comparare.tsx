import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Download } from 'lucide-react'
import { type ReactNode, useState } from 'react'
import { Link } from 'react-router'
import { toast } from 'sonner'
import { Bifa } from '@/components/formular'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { api, descarca } from '@/lib/api'
import { type AngajatComparat, type ComparareLuna, type IncarcareSume, SursaProgramVechi, useComparare } from '@/lib/comparare'
import { formatDataOra, formatLei, formatNumar, numeLuna } from '@/lib/format'
import { poateScrie, useEu } from '@/lib/sesiune'
import { cn } from '@/lib/utils'

const legatura = 'font-medium text-primary underline-offset-4 hover:underline'

/**
 * Prima lună de verificare: sumele plătite înainte (din programul vechi, aduse la import, sau dintr-un fișier Excel)
 * față de calculul programului nou, angajat cu angajat, cu explicația diferențelor cunoscute.
 */
export function Comparare() {
  const comparare = useComparare()
  const scrie = poateScrie(useEu().data)

  if (comparare.error) {
    return (
      <Ecran>
        <p className="text-destructive">{comparare.error.message}</p>
        <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
      </Ecran>
    )
  }
  if (!comparare.data) {
    return (
      <Ecran>
        <div className="space-y-4" aria-busy="true" aria-label="Se pregătește compararea">
          <Skeleton className="h-24 max-w-3xl" />
          <Skeleton className="h-48 max-w-5xl" />
        </div>
      </Ecran>
    )
  }

  const c = comparare.data
  return (
    <Ecran subtitlu={numeLuna(c.luna)}>
      <p className="max-w-prose text-muted-foreground">
        Calculați în program o lună pe care ați plătit-o deja cu programul de dinainte. Aici vedeți, angajat cu angajat, dacă
        venitul brut, contribuțiile, impozitul, reținerile și suma de plată ies la fel.
      </p>
      <SumeInainte c={c} scrie={scrie} />
      <Rezultat c={c} scrie={scrie} />
    </Ecran>
  )
}

function SumeInainte({ c, scrie }: { c: ComparareLuna; scrie: boolean }) {
  const qc = useQueryClient()
  const [fisier, setFisier] = useState<File | null>(null)
  const [probleme, setProbleme] = useState<IncarcareSume['probleme']>([])
  const [seDescarca, setSeDescarca] = useState(false)
  const incarca = useMutation({
    mutationFn: (f: File) => api.trimiteExcel<IncarcareSume>('/api/spital/luna/comparare/sume', f),
    onSuccess: async (r) => {
      setProbleme(r.probleme)
      if (r.probleme.length === 0) {
        await qc.invalidateQueries({ queryKey: ['comparare'] })
        toast.success(`Sumele plătite înainte au fost încărcate pentru ${r.salvati === 1 ? 'un angajat' : `${formatNumar(r.salvati)} angajați`}.`)
      }
    },
  })
  const descarcaModelul = async () => {
    setSeDescarca(true)
    try {
      await descarca('/api/spital/luna/comparare/model')
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Modelul nu s-a putut descărca.')
    } finally {
      setSeDescarca(false)
    }
  }

  return (
    <section aria-labelledby="sume-inainte" className="max-w-4xl space-y-4 rounded-lg border bg-card p-5">
      <h2 id="sume-inainte" className="text-xl">Sumele plătite înainte</h2>
      <p className="text-sm">
        {c.sursa === null
          ? 'Nu sunt încă sume de comparat pentru această lună.'
          : c.sursa === SursaProgramVechi
            ? `Aduse din programul vechi, odată cu datele spitalului (${formatDataOra(c.dataSume!)}).`
            : `Încărcate dintr-un fișier Excel pe ${formatDataOra(c.dataSume!)}.`}
      </p>
      {scrie && c.deschisa && (
        <div className="space-y-3 border-t pt-4">
          <p className="max-w-prose text-sm text-muted-foreground">
            {c.sursa === SursaProgramVechi
              ? 'Dacă ați plătit luna cu alt program, puteți încărca sumele dintr-un fișier Excel; ele le înlocuiesc pe cele din programul vechi.'
              : 'Descărcați modelul (are deja mărcile și numele angajaților), copiați în el sumele de pe statul de plată de dinainte și încărcați-l.'}
          </p>
          <div className="flex flex-wrap items-end gap-3">
            <Button variant="outline" className="h-9" disabled={seDescarca} onClick={descarcaModelul}>
              <Download />
              {seDescarca ? 'Se pregătește…' : 'Descarcă modelul Excel'}
            </Button>
            <div className="space-y-1.5">
              <Label htmlFor="fisier-sume">Fișierul completat</Label>
              <Input id="fisier-sume" type="file" accept=".xlsx" className="h-9 max-w-md" disabled={incarca.isPending}
                onChange={(e) => {
                  setFisier(e.target.files?.[0] ?? null)
                  setProbleme([])
                  incarca.reset()
                }} />
            </div>
            <Button className="h-9" disabled={!fisier || incarca.isPending} onClick={() => fisier && incarca.mutate(fisier)}>
              {incarca.isPending ? 'Se încarcă…' : 'Încarcă sumele'}
            </Button>
          </div>
          {incarca.error && (
            <Alert variant="destructive">
              <AlertDescription>{incarca.error.message}</AlertDescription>
            </Alert>
          )}
          {probleme.length > 0 && (
            <div className="space-y-2">
              <p className="text-sm">Corectați în fișier greșelile de mai jos și încărcați-l din nou. Nu s-a salvat nimic.</p>
              <Table aria-label="Ce trebuie corectat în fișier">
                <TableHeader>
                  <TableRow>
                    <TableHead className="text-right">Rândul</TableHead>
                    <TableHead>Coloana</TableHead>
                    <TableHead>Ce e greșit</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {probleme.map((p, i) => (
                    <TableRow key={i}>
                      <TableCell className="cifre text-right">{p.rand ?? ''}</TableCell>
                      <TableCell>{p.coloana ?? ''}</TableCell>
                      <TableCell className="whitespace-normal">{p.mesaj}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          )}
        </div>
      )}
    </section>
  )
}

function Rezultat({ c, scrie }: { c: ComparareLuna; scrie: boolean }) {
  const [doarDeVerificat, setDoarDeVerificat] = useState(true)
  const [seDescarca, setSeDescarca] = useState(false)
  if (c.sursa === null) return null
  if (c.dataCalcul === null) {
    return (
      <section className="max-w-4xl space-y-3 rounded-lg border bg-card p-5">
        <h2 className="text-xl">Rezultatul</h2>
        <p className="text-sm text-muted-foreground">Luna nu e calculată încă. Compararea apare după „Calculează luna”.</p>
        <Link to="/calcul" className={buttonVariants({ className: 'h-9' })}>Calculul lunii</Link>
      </section>
    )
  }

  const filtreaza = doarDeVerificat && c.neexplicati > 0
  const diferente = filtreaza ? c.diferente.filter((d) => d.explicatie === null) : c.diferente
  const descarcaRaportul = async () => {
    setSeDescarca(true)
    try {
      await descarca('/api/spital/luna/comparare/excel')
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Raportul nu s-a putut descărca.')
    } finally {
      setSeDescarca(false)
    }
  }

  return (
    <section aria-labelledby="rezultat" className="space-y-5">
      <div className="flex flex-wrap items-baseline justify-between gap-3">
        <div className="space-y-1">
          <h2 id="rezultat" className="text-xl">Rezultatul</h2>
          <p className="text-sm text-muted-foreground">Față de calculul din {formatDataOra(c.dataCalcul)}.</p>
        </div>
        {scrie && (
          <Button variant="outline" className="h-9" disabled={seDescarca} onClick={descarcaRaportul}>
            <Download />
            {seDescarca ? 'Se pregătește…' : 'Raportul în Excel'}
          </Button>
        )}
      </div>

      <dl className="grid max-w-4xl gap-px overflow-hidden rounded-lg border bg-border sm:grid-cols-4">
        <Cifra eticheta="Angajați comparați">{formatNumar(c.comparati)}</Cifra>
        <Cifra eticheta="Ies la fel">{formatNumar(c.identici)}</Cifra>
        <Cifra eticheta="Doar diferențe explicate">{formatNumar(c.explicati)}</Cifra>
        <Cifra eticheta="De verificat" evidentiat={c.neexplicati > 0}>{formatNumar(c.neexplicati)}</Cifra>
      </dl>
      {c.neexplicati === 0 && c.comparati > 0 && (
        <p className="text-sm">
          {c.explicati === 0
            ? 'Toți angajații comparați ies la fel.'
            : 'Nicio diferență de verificat: cele care există vin din greșeli ale programului vechi, corectate după lege.'}
        </p>
      )}

      <Table aria-label="Totaluri" className="max-w-3xl">
        <TableHeader>
          <TableRow>
            <TableHead>Suma</TableHead>
            <TableHead className="text-right">Înainte</TableHead>
            <TableHead className="text-right">Acum</TableHead>
            <TableHead className="text-right">Diferența</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {c.totaluri.filter((t) => t.angajati > 0).map((t) => (
            <TableRow key={t.suma}>
              <TableCell>{t.suma}</TableCell>
              <TableCell className="cifre text-right">{formatLei(t.inainte)}</TableCell>
              <TableCell className="cifre text-right">{formatLei(t.acum)}</TableCell>
              <TableCell className="cifre text-right">{formatLei(t.acum - t.inainte)}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>

      {c.diferente.length > 0 && (
        <div className="space-y-3">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h3 className="text-lg">Diferențele pe angajați</h3>
            {c.neexplicati > 0 && c.explicati > 0 && (
              <Bifa id="doar-de-verificat" text="Doar cele de verificat" checked={doarDeVerificat}
                onChange={(e) => setDoarDeVerificat(e.target.checked)} />
            )}
          </div>
          {c.neexplicati > 0 && (
            <p className="max-w-prose text-sm text-muted-foreground">
              O diferență de verificat vine de obicei din datele lunii (pontaj, sporuri, concedii, rețineri) introduse altfel
              decât în programul de dinainte. Deschideți fișa angajatului și comparați cu statul vechi.
            </p>
          )}
          <Table lunga aria-label="Diferențele pe angajați">
            <TableHeader>
              <TableRow>
                <TableHead className="text-right">Marca</TableHead>
                <TableHead>Numele</TableHead>
                <TableHead>Suma</TableHead>
                <TableHead className="text-right">Înainte</TableHead>
                <TableHead className="text-right">Acum</TableHead>
                <TableHead className="text-right">Diferența</TableHead>
                <TableHead>Explicația</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {diferente.map((d) => (
                <TableRow key={`${d.marca}-${d.suma}`}>
                  <TableCell className="cifre text-right">
                    <Link to={`/angajati/${d.marca}`} className={legatura}>{d.marca}</Link>
                  </TableCell>
                  <TableCell className="whitespace-nowrap">{d.nume}</TableCell>
                  <TableCell className="whitespace-nowrap">{d.suma}</TableCell>
                  <TableCell className="cifre text-right">{formatLei(d.inainte)}</TableCell>
                  <TableCell className="cifre text-right">{formatLei(d.acum)}</TableCell>
                  <TableCell className="cifre text-right">{formatLei(d.diferenta)}</TableCell>
                  <TableCell className={cn('min-w-72 whitespace-normal', d.explicatie === null ? 'font-medium text-destructive' : 'text-muted-foreground')}>
                    {d.explicatie ?? 'De verificat'}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}

      <ListaAngajati titlu="Au sume de dinainte, dar nu sunt în calculul nou" lista={c.doarInainte}
        detaliu="Verificați dacă sunt angajați în luna aceasta și dacă au fost calculați (lista de probleme de la calcul)." />
      <ListaAngajati titlu="Sunt în calculul nou, dar nu au sume de dinainte" lista={c.doarAcum}
        detaliu="Lipsesc din fișierul cu sumele plătite înainte sau nu erau plătiți în programul de dinainte." />
    </section>
  )
}

function ListaAngajati({ titlu, lista, detaliu }: { titlu: string; lista: AngajatComparat[]; detaliu: string }) {
  if (lista.length === 0) return null
  return (
    <div className="max-w-3xl space-y-2">
      <h3 className="text-lg">{titlu}</h3>
      <p className="text-sm text-muted-foreground">{detaliu}</p>
      <ul className="columns-1 gap-6 text-sm sm:columns-2">
        {lista.map((a) => (
          <li key={a.marca}>
            <Link to={`/angajati/${a.marca}`} className={legatura}>{a.marca}</Link> {a.nume}
          </li>
        ))}
      </ul>
    </div>
  )
}

function Cifra({ eticheta, evidentiat = false, children }: { eticheta: string; evidentiat?: boolean; children: ReactNode }) {
  return (
    <div className="bg-card p-4">
      <dt className="text-sm text-muted-foreground">{eticheta}</dt>
      <dd className={cn('mt-1 font-heading text-2xl', evidentiat && 'text-destructive')}>{children}</dd>
    </div>
  )
}

function Ecran({ subtitlu, children }: { subtitlu?: string; children: ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl">Comparare cu plata de dinainte</h1>
        {subtitlu && <p className="text-muted-foreground first-letter:uppercase">{subtitlu}</p>}
      </header>
      {children}
    </div>
  )
}
