import { useMutation, useQueryClient } from '@tanstack/react-query'
import { ArrowLeft } from 'lucide-react'
import { type ReactNode, useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useParams } from 'react-router'
import { toast } from 'sonner'
import { ConturiSpital } from '@/components/ConturiSpital'
import { ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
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
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import {
  cuiFaraRo,
  esteCuiValid,
  numeImportat,
  type RezultatImport,
  type RezultatImportExcel,
  type StareSpital,
  textStareSpital,
  useSpital,
  type VerificareImport,
  type VerificareImportExcel,
} from '@/lib/administrare'
import { api, descarca } from '@/lib/api'
import { formatData, formatNumar, numeLuna } from '@/lib/format'
import { useTrimitere } from '@/lib/formular'

/** Fișa unui spital (super-admin): datele lui, starea, configurarea din șablon (dacă e gol) și conturile. */
export function Spital() {
  const { cod = '' } = useParams()
  const spital = useSpital(cod)

  if (spital.error) {
    return (
      <Pagina>
        <h1 className="text-3xl">Spitalul</h1>
        <p className="text-destructive">{spital.error.message}</p>
      </Pagina>
    )
  }
  if (!spital.data) {
    return (
      <Pagina>
        <Skeleton className="h-64" aria-busy="true" aria-label="Se încarcă" />
      </Pagina>
    )
  }
  const s = spital.data
  return (
    <Pagina>
      <DateSpital s={s} />

      {s.problemaBaza && (
        <Alert variant="destructive">
          <AlertTitle>Baza spitalului nu se poate citi</AlertTitle>
          <AlertDescription>{s.problemaBaza}</AlertDescription>
        </Alert>
      )}
      {s.activ && !s.problemaBaza && !s.configurat && (
        <>
          <ImportVechi s={s} />
          <Neconfigurat s={s} />
        </>
      )}
      {s.activ && !s.problemaBaza && s.configurat && s.angajati === 0 && !s.ultimaLunaInchisa && <ImportExcel s={s} />}

      <dl className="grid max-w-4xl gap-x-8 gap-y-4 sm:grid-cols-4">
        <Cifra eticheta="Starea">{textStareSpital(s)}</Cifra>
        <Cifra eticheta="Angajați">{formatNumar(s.angajati)}</Cifra>
        <Cifra eticheta="Luna de lucru">{s.lunaDeLucru ? numeLuna(s.lunaDeLucru) : 'Nepornită'}</Cifra>
        <Cifra eticheta="Ultima lună închisă">{s.ultimaLunaInchisa ? numeLuna(s.ultimaLunaInchisa) : 'Niciuna'}</Cifra>
      </dl>

      <section aria-labelledby="conturi" className="space-y-3">
        <h2 id="conturi" className="text-xl">Conturile spitalului</h2>
        <p className="max-w-prose text-sm text-muted-foreground">
          De obicei conturile colegilor le face administratorul spitalului. De aici se poate ajuta când el lipsește sau și-a
          uitat parola.
        </p>
        <ConturiSpital adresa={`/api/admin/spitale/${s.cod}/utilizatori`} />
      </section>
    </Pagina>
  )
}

interface ValoriDate {
  nume: string
  cui: string
  adresa: string
}

/** Numele, CUI-ul și adresa (se folosesc în D112 și pe statele de plată); se modifică pe loc. */
function DateSpital({ s }: { s: StareSpital }) {
  const [modific, setModific] = useState(false)
  const form = useForm<ValoriDate>({ values: { nume: s.nume, cui: s.cui, adresa: s.adresa } })
  const { trimite, seSalveaza, probleme } = useTrimitere(form, (v) => api.put<StareSpital>(`/api/admin/spitale/${s.cod}`, v), {
    deReincarcat: [['admin-spitale']],
    confirmare: 'Datele spitalului au fost salvate.',
    dupa: () => setModific(false),
  })
  const e = form.formState.errors

  if (!modific) {
    return (
      <header className="space-y-2">
        <h1 className="text-3xl">{s.nume}</h1>
        <p className="text-muted-foreground">
          <span className="cifre">CUI {s.cui || 'nescris'}</span>
          {s.adresa && <>, {s.adresa}</>}
        </p>
        <p className="text-sm text-muted-foreground">
          Codul în program: {s.cod}. Pus în funcțiune pe {formatData(s.dataCreare)}
          {s.dataDezactivare && `, dezactivat pe ${formatData(s.dataDezactivare)}`}.
        </p>
        <Button variant="outline" size="sm" onClick={() => setModific(true)}>Modifică datele spitalului</Button>
      </header>
    )
  }
  return (
    <form className="max-w-4xl space-y-4 rounded-lg border bg-card p-5" onSubmit={trimite} noValidate aria-label="Datele spitalului">
      <h1 className="text-2xl">Datele spitalului</h1>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="nume" eticheta="Numele spitalului" eroare={e.nume?.message} lat>
          <Input id="nume" className="h-9" autoFocus aria-invalid={!!e.nume}
            {...form.register('nume', { validate: (v) => v.trim() !== '' || 'Scrieți numele spitalului.' })} />
        </Camp>
        <Camp id="cui" eticheta="Codul fiscal (CUI)" eroare={e.cui?.message}>
          <Input id="cui" className="cifre h-9" aria-invalid={!!e.cui}
            {...form.register('cui', {
              validate: (v) =>
                cuiFaraRo(v) === ''
                  ? 'Scrieți codul fiscal (CUI) al spitalului; e nevoie de el în D112.'
                  : esteCuiValid(v) || 'CUI-ul nu e corect: cifra de control nu se potrivește.',
            })} />
        </Camp>
        <Camp id="adresa" eticheta="Adresa" eroare={e.adresa?.message} lat>
          <Input id="adresa" className="h-9" aria-invalid={!!e.adresa} {...form.register('adresa')} />
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={() => { form.reset(); setModific(false) }} />
    </form>
  )
}

/** Spitalul fără configurare: așteaptă importul din programul vechi sau se configurează din șablonul național. */
function Neconfigurat({ s }: { s: StareSpital }) {
  const [intreb, setIntreb] = useState(false)
  const qc = useQueryClient()
  const sablon = useMutation({
    mutationFn: () => api.post<StareSpital>(`/api/admin/spitale/${s.cod}/sablon`),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ['admin-spitale'] })
      setIntreb(false)
      toast.success('Spitalul a fost configurat din șablonul național.')
    },
    onError: (e) => {
      setIntreb(false)
      toast.error(e.message)
    },
  })
  return (
    <Alert className="max-w-4xl">
      <AlertTitle>Fără programul vechi?</AlertTitle>
      <AlertDescription className="space-y-3">
        <p>
          Dacă spitalul își introduce angajații direct în program, configurați-l din șablonul național (parametrii legali,
          nomenclatoarele naționale, setările obișnuite). Angajații se pot aduce apoi dintr-un fișier Excel, după un model.
        </p>
        <Button variant="outline" size="sm" onClick={() => setIntreb(true)}>Configurează din șablonul național</Button>
      </AlertDescription>
      <AlertDialog open={intreb} onOpenChange={(d) => !d && !sablon.isPending && setIntreb(false)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Configurați {s.nume} din șablonul național?</AlertDialogTitle>
            <AlertDialogDescription>
              După aceasta, importul din programul vechi nu se mai poate face în acest spital (el cere o bază goală).
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={sablon.isPending}>Renunță</AlertDialogCancel>
            <AlertDialogAction disabled={sablon.isPending} onClick={() => sablon.mutate()}>
              {sablon.isPending ? 'Se configurează…' : 'Configurează'}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </Alert>
  )
}

/**
 * Importul din programul vechi, dintr-o arhivă ZIP a dosarului programului: întâi verificarea (ce s-a găsit, ce s-a
 * schimbat, ce oprește importul), apoi importul, cu aceeași arhivă. Arhiva nu se păstrează pe server.
 */
function ImportVechi({ s }: { s: StareSpital }) {
  const qc = useQueryClient()
  const [arhiva, setArhiva] = useState<File | null>(null)
  const [verificare, setVerificare] = useState<VerificareImport | null>(null)
  const adresa = `/api/admin/spitale/${s.cod}/import`

  const verifica = useMutation({
    mutationFn: (f: File) => api.trimiteArhiva<VerificareImport>(`${adresa}/verificare`, f),
    onSuccess: (v) => setVerificare(v),
  })
  const importa = useMutation({
    mutationFn: (f: File) => api.trimiteArhiva<RezultatImport>(adresa, f),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ['admin-spitale'] })
      toast.success(`Datele au fost importate: ${formatNumar(r.import.angajati)} angajați, luna de lucru ${numeLuna(r.import.lunaCurenta)}.`)
    },
  })
  const lucreaza = verifica.isPending || importa.isPending
  const eroare = verifica.error ?? importa.error

  return (
    <section aria-labelledby="import-vechi" className="max-w-4xl space-y-4 rounded-lg border bg-card p-5">
      <h2 id="import-vechi" className="text-xl">Importul din programul vechi</h2>
      <p className="max-w-prose text-sm text-muted-foreground">
        Cereți spitalului dosarul programului vechi (cel care conține fișierul Inchlun.dbf și dosarul Data), strâns într-o
        arhivă ZIP: clic dreapta pe dosar, „Trimitere la”, „Folder comprimat (arhivat)”. Programul citește din arhivă doar
        tabelele de care are nevoie și nu o păstrează.
      </p>
      <div className="flex flex-wrap items-end gap-3">
        <div className="space-y-1.5">
          <Label htmlFor="arhiva">Arhiva ZIP cu dosarul programului vechi</Label>
          <Input id="arhiva" type="file" accept=".zip,application/zip" className="h-9 max-w-md" disabled={lucreaza}
            onChange={(e) => {
              setArhiva(e.target.files?.[0] ?? null)
              setVerificare(null)
              verifica.reset()
              importa.reset()
            }} />
        </div>
        <Button className="h-9" variant={verificare ? 'outline' : 'default'} disabled={!arhiva || lucreaza} onClick={() => arhiva && verifica.mutate(arhiva)}>
          {verifica.isPending ? 'Se citește arhiva…' : 'Verifică arhiva'}
        </Button>
      </div>
      {verifica.isPending && <p className="text-sm text-muted-foreground">Arhiva se încarcă și se citește. La un spital mare durează un minut sau două.</p>}
      {eroare && (
        <Alert variant="destructive">
          <AlertDescription>{eroare.message}</AlertDescription>
        </Alert>
      )}

      {verificare && (
        <div className="space-y-4 border-t pt-4">
          <dl className="grid gap-x-8 gap-y-3 sm:grid-cols-3">
            <Cifra eticheta="Unitatea din programul vechi">
              {verificare.numeUnitate || 'Fără nume'}
              {verificare.cuiUnitate && <span className="cifre block font-normal text-muted-foreground">CUI {verificare.cuiUnitate}</span>}
            </Cifra>
            <Cifra eticheta="Luna curentă în programul vechi">{numeLuna(verificare.lunaCurenta)}</Cifra>
            <Cifra eticheta="Angajați">{formatNumar(verificare.angajati)}</Cifra>
          </dl>
          {verificare.opresc.length > 0 && (
            <Alert variant="destructive">
              <AlertTitle>Importul nu se poate face</AlertTitle>
              <AlertDescription>
                <ul className="list-disc space-y-1 pl-4">
                  {verificare.opresc.map((o) => <li key={o}>{o}</li>)}
                </ul>
              </AlertDescription>
            </Alert>
          )}
          <Table aria-label="Ce se importă" className="max-w-md">
            <TableHeader>
              <TableRow>
                <TableHead>Ce se importă</TableHead>
                <TableHead className="text-right">Câte</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {verificare.gasite.map((g) => (
                <TableRow key={g.ce}>
                  <TableCell>{numeImportat(g.ce)}</TableCell>
                  <TableCell className="cifre text-right">{formatNumar(g.cate)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
          {verificare.observatii.length > 0 && (
            <details className="text-sm">
              <summary className="cursor-pointer font-medium">
                Ce s-a schimbat sau s-a lăsat deoparte la import ({verificare.observatii.length})
              </summary>
              <ul className="mt-2 max-w-prose list-disc space-y-1 pl-5 text-muted-foreground">
                {verificare.observatii.map((o, i) => <li key={i}>{o}</li>)}
              </ul>
            </details>
          )}
          <div className="flex flex-wrap items-center gap-3">
            <Button className="h-9" disabled={!arhiva || lucreaza || verificare.opresc.length > 0} onClick={() => arhiva && importa.mutate(arhiva)}>
              {importa.isPending ? 'Se importă…' : 'Importă datele'}
            </Button>
            {importa.isPending && <span className="text-sm text-muted-foreground">Durează câteva minute; nu închideți pagina.</span>}
          </div>
        </div>
      )}
    </section>
  )
}

/** Luna curentă, ca „aaaa-ll” (valoarea implicită a primei luni în program). */
function lunaDeAzi(): string {
  const d = new Date()
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`
}

/**
 * Importul angajaților dintr-un fișier Excel, pentru un spital configurat din șablon și fără angajați: modelul cu listele
 * spitalului, prima lună în program, verificarea fișierului (greșelile pe foaie, rând și coloană) și importul.
 */
function ImportExcel({ s }: { s: StareSpital }) {
  const qc = useQueryClient()
  const [fisier, setFisier] = useState<File | null>(null)
  const [luna, setLuna] = useState(s.lunaDeLucru?.slice(0, 7) ?? lunaDeAzi())
  const [verificare, setVerificare] = useState<VerificareImportExcel | null>(null)
  const [seDescarca, setSeDescarca] = useState(false)
  const adresa = `/api/admin/spitale/${s.cod}/import-excel`
  const cuLuna = (cale: string) => `${cale}?luna=${luna}-01`

  const verifica = useMutation({
    mutationFn: (f: File) => api.trimiteExcel<VerificareImportExcel>(cuLuna(`${adresa}/verificare`), f),
    onSuccess: (v) => setVerificare(v),
  })
  const importa = useMutation({
    mutationFn: (f: File) => api.trimiteExcel<RezultatImportExcel>(cuLuna(adresa), f),
    onSuccess: async (r) => {
      await qc.invalidateQueries({ queryKey: ['admin-spitale'] })
      toast.success(`Angajații au fost importați: ${formatNumar(r.import.angajati)} persoane, luna de lucru ${numeLuna(r.import.luna)}.`)
    },
  })
  const lucreaza = verifica.isPending || importa.isPending
  const eroare = verifica.error ?? importa.error
  const descarcaModelul = async () => {
    setSeDescarca(true)
    try {
      await descarca(`${adresa}/model`)
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Modelul nu s-a putut descărca.')
    } finally {
      setSeDescarca(false)
    }
  }
  const schimbat = () => {
    setVerificare(null)
    verifica.reset()
    importa.reset()
  }
  const sePoateImporta = verificare !== null && verificare.opresc.length === 0 && verificare.totalProbleme === 0

  return (
    <section aria-labelledby="import-excel" className="max-w-4xl space-y-4 rounded-lg border bg-card p-5">
      <h2 id="import-excel" className="text-xl">Angajații din Excel</h2>
      <p className="max-w-prose text-sm text-muted-foreground">
        Dați spitalului modelul de mai jos. Îl completează cu funcțiile, locurile de muncă și angajații (opțional sporurile,
        persoanele în întreținere și veniturile din ultimele 6 luni), apoi vi-l trimite înapoi. Sporurile se pun întâi în
        program, la Nomenclatoare, de un cont al spitalului; modelul descărcat după aceea le are în listă.
      </p>
      <Button variant="outline" size="sm" disabled={seDescarca} onClick={descarcaModelul}>
        {seDescarca ? 'Se pregătește…' : 'Descarcă modelul Excel'}
      </Button>

      <div className="flex flex-wrap items-end gap-3 border-t pt-4">
        <div className="space-y-1.5">
          <Label htmlFor="luna-import">Prima lună lucrată în program</Label>
          <Input id="luna-import" type="month" className="h-9 w-48" value={luna} disabled={lucreaza || !!s.lunaDeLucru}
            onChange={(e) => {
              setLuna(e.target.value)
              schimbat()
            }} />
        </div>
        <div className="space-y-1.5">
          <Label htmlFor="fisier-excel">Fișierul Excel completat</Label>
          <Input id="fisier-excel" type="file" accept=".xlsx" className="h-9 max-w-md" disabled={lucreaza}
            onChange={(e) => {
              setFisier(e.target.files?.[0] ?? null)
              schimbat()
            }} />
        </div>
        <Button className="h-9" variant={verificare ? 'outline' : 'default'} disabled={!fisier || !luna || lucreaza}
          onClick={() => fisier && verifica.mutate(fisier)}>
          {verifica.isPending ? 'Se verifică…' : 'Verifică fișierul'}
        </Button>
      </div>
      {verifica.isPending && (
        <p className="text-sm text-muted-foreground">Fiecare angajat trece prin verificările de la angajare. La un spital mare durează un minut.</p>
      )}
      {eroare && (
        <Alert variant="destructive">
          <AlertDescription>{eroare.message}</AlertDescription>
        </Alert>
      )}

      {verificare && (
        <div className="space-y-4 border-t pt-4">
          {verificare.opresc.length > 0 && (
            <Alert variant="destructive">
              <AlertTitle>Importul nu se poate face</AlertTitle>
              <AlertDescription>
                <ul className="list-disc space-y-1 pl-4">
                  {verificare.opresc.map((o) => <li key={o}>{o}</li>)}
                </ul>
              </AlertDescription>
            </Alert>
          )}
          {verificare.opresc.length === 0 && (
            <dl className="grid gap-x-8 gap-y-3 sm:grid-cols-3">
              <Cifra eticheta="Prima lună în program">{numeLuna(verificare.luna)}</Cifra>
              <Cifra eticheta="Angajați">{formatNumar(verificare.angajati)}</Cifra>
              <Cifra eticheta="Greșeli în fișier">{verificare.totalProbleme === 0 ? 'Niciuna' : formatNumar(verificare.totalProbleme)}</Cifra>
            </dl>
          )}
          {verificare.totalProbleme > 0 && (
            <div className="space-y-2">
              <p className="text-sm">
                Corectați în fișier greșelile de mai jos, salvați-l și verificați-l din nou. Nu s-a scris nimic în program.
                {verificare.totalProbleme > verificare.probleme.length &&
                  ` Se arată primele ${formatNumar(verificare.probleme.length)} din ${formatNumar(verificare.totalProbleme)}.`}
              </p>
              <Table aria-label="Ce trebuie corectat în fișier">
                <TableHeader>
                  <TableRow>
                    <TableHead>Foaia</TableHead>
                    <TableHead className="text-right">Rândul</TableHead>
                    <TableHead>Coloana</TableHead>
                    <TableHead>Ce e greșit</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {verificare.probleme.map((p, i) => (
                    <TableRow key={i}>
                      <TableCell className="whitespace-nowrap">{p.foaie}</TableCell>
                      <TableCell className="cifre text-right">{p.rand ?? ''}</TableCell>
                      <TableCell>{p.coloana ?? ''}</TableCell>
                      <TableCell className="whitespace-normal">{p.mesaj}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          )}
          {sePoateImporta && (
            <Table aria-label="Ce se importă" className="max-w-md">
              <TableHeader>
                <TableRow>
                  <TableHead>Ce s-a găsit în fișier</TableHead>
                  <TableHead className="text-right">Câte</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {verificare.gasite.map((g) => (
                  <TableRow key={g.ce}>
                    <TableCell>{numeImportat(g.ce)}</TableCell>
                    <TableCell className="cifre text-right">{formatNumar(g.cate)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
          {verificare.observatii.length > 0 && (
            <ul className="max-w-prose list-disc space-y-1 pl-5 text-sm text-muted-foreground">
              {verificare.observatii.map((o, i) => <li key={i}>{o}</li>)}
            </ul>
          )}
          {sePoateImporta && (
            <div className="flex flex-wrap items-center gap-3">
              <Button className="h-9" disabled={!fisier || lucreaza} onClick={() => fisier && importa.mutate(fisier)}>
                {importa.isPending ? 'Se importă…' : 'Importă angajații'}
              </Button>
              <span className="text-sm text-muted-foreground">
                {importa.isPending ? 'Nu închideți pagina.' : 'Fișierul e corect. Importul pornește și luna de lucru.'}
              </span>
            </div>
          )}
        </div>
      )}
    </section>
  )
}

function Cifra({ eticheta, children }: { eticheta: string; children: ReactNode }) {
  return (
    <div>
      <dt className="text-sm text-muted-foreground">{eticheta}</dt>
      <dd className="mt-1 font-medium">{children}</dd>
    </div>
  )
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
