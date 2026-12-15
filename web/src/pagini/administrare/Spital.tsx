import { useMutation, useQueryClient } from '@tanstack/react-query'
import { ListaAcces } from '@/pagini/JurnalAcces'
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
import { AlegereLuna } from '@/components/data'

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
      {s.problemaCheie && (
        <Alert variant="destructive">
          <AlertTitle>Cheia CNP a spitalului nu e în ordine</AlertTitle>
          <AlertDescription>{s.problemaCheie}</AlertDescription>
        </Alert>
      )}
      {s.activ && !s.problemaBaza && !s.configurat && (
        <>
          <ImportVechi s={s} />
          <Neconfigurat s={s} />
        </>
      )}
      {s.activ && !s.problemaBaza && s.configurat && s.angajati === 0 && !s.ultimaLunaInchisa && <ImportExcel s={s} />}

      {s.dataStergere && (
        <Alert className="max-w-4xl">
          <AlertTitle>Datele spitalului au fost șterse definitiv pe {formatData(s.dataStergere)}</AlertTitle>
          <AlertDescription>
            Baza de date, cheia CNP și conturile spitalului nu mai există. Rămâne doar acest rând, ca evidență
            {s.dataExport && `; datele au fost exportate pe ${formatData(s.dataExport)}`}.
          </AlertDescription>
        </Alert>
      )}
      {!s.dataStergere && (
      <dl className="grid max-w-4xl gap-x-8 gap-y-4 sm:grid-cols-4">
        <Cifra eticheta="Starea">{textStareSpital(s)}</Cifra>
        <Cifra eticheta="Angajați">{formatNumar(s.angajati)}</Cifra>
        <Cifra eticheta="Luna de lucru">{s.lunaDeLucru ? numeLuna(s.lunaDeLucru) : 'Nepornită'}</Cifra>
        <Cifra eticheta="Ultima lună închisă">{s.ultimaLunaInchisa ? numeLuna(s.ultimaLunaInchisa) : 'Niciuna'}</Cifra>
      </dl>
      )}

      {!s.dataStergere && (
        <section aria-labelledby="conturi" className="space-y-3">
          <h2 id="conturi" className="text-xl">Conturile spitalului</h2>
          <p className="max-w-prose text-sm text-muted-foreground">
            De obicei conturile colegilor le face administratorul spitalului. De aici se poate ajuta când el lipsește sau și-a
            uitat parola.
          </p>
          <ConturiSpital adresa={`/api/admin/spitale/${s.cod}/utilizatori`} />
        </section>
      )}

      <section aria-labelledby="acces" className="space-y-3">
        <h2 id="acces" className="text-xl">Jurnalul accesului</h2>
        <p className="max-w-prose text-sm text-muted-foreground">
          Cine a intrat în program la acest spital, cine a deschis fișe de angajați și cine a descărcat fișiere cu date personale
          (inclusiv exporturile făcute de aici); ultimele 12 luni.
        </p>
        <ListaAcces cale={`/api/admin/jurnal-acces?spital=${encodeURIComponent(s.cod)}`} />
      </section>

      <IncetareContract s={s} />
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
        {!s.dataStergere && (
          <Button variant="outline" size="sm" onClick={() => setModific(true)}>Modifică datele spitalului</Button>
        )}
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
          <AlegereLuna id="luna-import" valoare={luna} disabled={lucreaza || !!s.lunaDeLucru}
            schimba={(l) => {
              setLuna(l)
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

/** O întrebare de confirmare înainte de o operație importantă (dezactivare, ștergere). */
function Confirmare({ deschis, inchide, titlu, text, buton, lucreaza, laConfirmare, distructiv }: {
  deschis: boolean
  inchide: () => void
  titlu: string
  text: ReactNode
  buton: string
  lucreaza: boolean
  laConfirmare: () => void
  distructiv?: boolean
}) {
  return (
    <AlertDialog open={deschis} onOpenChange={(d) => !d && !lucreaza && inchide()}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{titlu}</AlertDialogTitle>
          <AlertDialogDescription>{text}</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={lucreaza}>Renunță</AlertDialogCancel>
          <AlertDialogAction disabled={lucreaza} onClick={laConfirmare} variant={distructiv ? 'destructive' : 'default'}>
            {buton}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  )
}

/**
 * Încetarea contractului cu spitalul: dezactivarea (conturile nu mai intră; se poate anula), exportul complet al datelor
 * (arhiva ZIP pentru spital) și, la cel puțin 30 de zile după dezactivare și după export, ștergerea definitivă.
 */
function IncetareContract({ s }: { s: StareSpital }) {
  const qc = useQueryClient()
  const [intrebare, setIntrebare] = useState<'dezactivare' | 'stergere' | null>(null)
  const [codTastat, setCodTastat] = useState('')
  const [eroareCod, setEroareCod] = useState<string | null>(null)
  const dupa = (mesaj: string) => async () => {
    await qc.invalidateQueries({ queryKey: ['admin-spitale'] })
    setIntrebare(null)
    toast.success(mesaj)
  }
  const laEroare = (e: Error) => {
    setIntrebare(null)
    toast.error(e.message)
  }
  const dezactivare = useMutation({
    mutationFn: () => api.post<StareSpital>(`/api/admin/spitale/${s.cod}/dezactivare`),
    onSuccess: dupa('Spitalul a fost dezactivat. Exportați acum datele lui.'),
    onError: laEroare,
  })
  const reactivare = useMutation({
    mutationFn: () => api.post<StareSpital>(`/api/admin/spitale/${s.cod}/reactivare`),
    onSuccess: dupa('Spitalul lucrează din nou.'),
    onError: laEroare,
  })
  const exportul = useMutation({
    // Exportul se notează după ce browserul a primit toată arhiva (o descărcare căzută nu contează ca export).
    mutationFn: async () => {
      await descarca(`/api/admin/spitale/${s.cod}/export`)
      await api.post(`/api/admin/spitale/${s.cod}/export/primit`)
    },
    onSuccess: dupa('Arhiva cu datele spitalului a fost descărcată.'),
    onError: laEroare,
  })
  const stergere = useMutation({
    mutationFn: () => api.post<StareSpital>(`/api/admin/spitale/${s.cod}/stergere`, { cod: codTastat }),
    onSuccess: dupa('Datele spitalului au fost șterse definitiv.'),
    onError: (e) => {
      setIntrebare(null)
      setEroareCod(e.message)
    },
  })
  if (s.dataStergere) return null

  return (
    <section aria-labelledby="incetare" className="max-w-4xl space-y-4 rounded-lg border p-5">
      <div className="space-y-1">
        <h2 id="incetare" className="text-xl">Încetarea contractului</h2>
        <p className="max-w-prose text-sm text-muted-foreground">
          Când spitalul nu mai folosește programul: întâi îl dezactivați (conturile lui nu mai pot intra, datele nu se mai
          schimbă), apoi îi exportați toate datele și i le dați. După {30} de zile de la dezactivare, datele se pot șterge
          definitiv de la noi. Spitalul păstrează statele de plată 50 de ani, din arhiva primită.
        </p>
      </div>

      <div className="space-y-2">
        <h3 className="font-medium">Exportul datelor</h3>
        <p className="max-w-prose text-sm text-muted-foreground">
          O arhivă ZIP cu toate datele (câte un fișier pe tabel), angajații în Excel și statul de plată al fiecărei luni
          calculate, în PDF și Excel. Conține CNP-urile în clar: trimiteți-o spitalului pe un drum sigur, nu pe e-mail.
          {s.dataExport ? ` Ultimul export: ${formatData(s.dataExport)}.` : ' Nu s-a făcut încă niciun export.'}
        </p>
        <Button variant="outline" onClick={() => exportul.mutate()} disabled={exportul.isPending}>
          {exportul.isPending ? 'Se pregătește arhiva…' : 'Exportă toate datele'}
        </Button>
      </div>

      {s.activ ? (
        <div className="space-y-2">
          <h3 className="font-medium">Dezactivarea</h3>
          <Button variant="outline" onClick={() => setIntrebare('dezactivare')}>Dezactivează spitalul</Button>
        </div>
      ) : (
        <>
          <div className="space-y-2">
            <h3 className="font-medium">Dezactivat pe {formatData(s.dataDezactivare)}</h3>
            <p className="max-w-prose text-sm text-muted-foreground">
              Conturile spitalului nu pot intra. Dacă spitalul continuă totuși, reactivați-l: datele lui sunt neatinse.
            </p>
            <Button variant="outline" onClick={() => reactivare.mutate()} disabled={reactivare.isPending}>
              Reactivează spitalul
            </Button>
          </div>
          <div className="space-y-2">
            <h3 className="font-medium">Ștergerea definitivă</h3>
            {s.stergereDe === null ? (
              <p className="max-w-prose text-sm text-muted-foreground">
                Se poate abia după ce exportați datele (un export făcut după dezactivare).
              </p>
            ) : !s.poateFiSters ? (
              <p className="max-w-prose text-sm text-muted-foreground">
                Datele se pot șterge din {formatData(s.stergereDe)}, la {30} de zile după dezactivare.
              </p>
            ) : (
              <div className="space-y-3">
                <p className="max-w-prose text-sm text-muted-foreground">
                  Se șterg baza de date a spitalului, cheia CNP și conturile lui. Nu se mai poate anula.
                </p>
                <div className="max-w-sm space-y-1.5">
                  <Label htmlFor="cod-stergere">Scrieți codul spitalului ({s.cod}) ca să confirmați</Label>
                  <Input id="cod-stergere" className="h-9" value={codTastat} aria-invalid={!!eroareCod}
                    onChange={(e) => { setCodTastat(e.target.value); setEroareCod(null) }} />
                  {eroareCod && <p className="text-sm text-destructive">{eroareCod}</p>}
                </div>
                <Button variant="destructive" disabled={codTastat.trim() !== s.cod} onClick={() => setIntrebare('stergere')}>
                  Șterge definitiv datele
                </Button>
              </div>
            )}
          </div>
        </>
      )}

      <Confirmare
        deschis={intrebare === 'dezactivare'}
        inchide={() => setIntrebare(null)}
        titlu={`Dezactivați ${s.nume}?`}
        text="Conturile spitalului nu vor mai putea intra în program, iar datele lui nu se mai schimbă. Se poate anula oricând, cu „Reactivează spitalul”."
        buton={dezactivare.isPending ? 'Se dezactivează…' : 'Dezactivează'}
        lucreaza={dezactivare.isPending}
        laConfirmare={() => dezactivare.mutate()}
      />
      <Confirmare
        deschis={intrebare === 'stergere'}
        inchide={() => setIntrebare(null)}
        titlu={`Ștergeți definitiv datele spitalului ${s.nume}?`}
        text="Baza de date, cheia CNP și conturile spitalului se șterg pentru totdeauna. Spitalul are datele doar din arhiva exportată."
        buton={stergere.isPending ? 'Se șterge…' : 'Șterge definitiv'}
        lucreaza={stergere.isPending}
        laConfirmare={() => stergere.mutate()}
        distructiv
      />
    </section>
  )
}
