import { ArrowDown, ArrowUp, Download } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useSearchParams } from 'react-router'
import { Alegere, Bifa, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { descarca } from '@/lib/api'
import { formatDataOra, formatLei, numeLuna } from '@/lib/format'
import { useTrimitere } from '@/lib/formular'
import {
  numeGrupa,
  poateModificaNota,
  salveazaRandNota,
  useDefinitieNota,
  useNotaContabila,
  useSchimbareRanduri,
  type DefinitieNota,
  type GrupaSuma,
  type RandNota,
} from '@/lib/notaContabila'
import { parametriRecapitulatie, type AlegereRecapitulatie } from '@/lib/recapitulatie'
import { useEu } from '@/lib/sesiune'
import { ListaNomenclator } from './nomenclatoare/comun'

/**
 * Nota contabilă de salarii: nota unei luni calculate (tot spitalul, un loc de muncă sau o sursă de finanțare; PDF-ul are
 * și nota fiecărui loc de muncă) și rândurile ei (conturile și sumele adunate), pe care le modifică contabilul.
 * Partea aleasă stă în adresă: ?vedere=randuri, ?luna=2026-09&loc=….
 */
export function NotaContabila() {
  const [parametri, setParametri] = useSearchParams()
  const vedere = parametri.get('vedere') === 'randuri' ? 'randuri' : 'luna'
  const arata = (v: string) => {
    const p = new URLSearchParams(parametri)
    if (v === 'randuri') p.set('vedere', 'randuri')
    else p.delete('vedere')
    setParametri(p, { replace: true })
  }
  return (
    <div className="mx-auto max-w-6xl space-y-5">
      <header className="space-y-1">
        <h1 className="text-3xl">Notă contabilă</h1>
        <p className="text-muted-foreground">Înregistrarea salariilor lunii în contabilitate: conturi, articole bugetare și sume.</p>
      </header>
      <Tabs value={vedere} onValueChange={(v) => arata(String(v))} className="gap-4">
        <TabsList>
          <TabsTrigger value="luna">Nota lunii</TabsTrigger>
          <TabsTrigger value="randuri">Rândurile notei</TabsTrigger>
        </TabsList>
        <TabsContent value="luna" className="space-y-4">
          {vedere === 'luna' && <NotaLunii laRanduri={() => arata('randuri')} />}
        </TabsContent>
        <TabsContent value="randuri" className="space-y-4">
          {vedere === 'randuri' && <Randuri />}
        </TabsContent>
      </Tabs>
    </div>
  )
}

// ------------------------------------------------------------------ nota lunii

function NotaLunii({ laRanduri }: { laRanduri: () => void }) {
  const [parametri, setParametri] = useSearchParams()
  const aleasa = parametri.get('luna')
  const alegere: AlegereRecapitulatie = {
    luna: aleasa && /^\d{4}-\d{2}$/.test(aleasa) ? `${aleasa}-01` : undefined,
    loc: parametri.get('loc') ?? undefined,
    sursa: parametri.get('sursa') ?? undefined,
  }
  const nota = useNotaContabila(alegere)
  const schimba = (cheie: 'luna' | 'loc' | 'sursa', valoare: string) => {
    const p = new URLSearchParams(parametri)
    if (valoare) p.set(cheie, cheie === 'luna' ? valoare.slice(0, 7) : valoare)
    else p.delete(cheie)
    setParametri(p, { replace: true })
  }

  if (nota.error) {
    return (
      <>
        <p className="text-destructive">{nota.error.message}</p>
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" className="h-9" onClick={laRanduri}>Rândurile notei</Button>
          {(alegere.luna || alegere.loc || alegere.sursa) && (
            <Link to="/nota-contabila" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Tot spitalul, ultima lună calculată</Link>
          )}
          <Link to="/calcul" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Calculul lunii</Link>
        </div>
      </>
    )
  }
  if (!nota.data) {
    return (
      <div className="space-y-4" aria-busy="true" aria-label="Se pregătește nota contabilă">
        <Skeleton className="h-10 w-full max-w-2xl" />
        <Skeleton className="h-[28rem]" />
      </div>
    )
  }

  const d = nota.data
  const n = d.nota
  return (
    <>
      <div className="flex flex-wrap items-end gap-4">
        <Camp id="luna" eticheta="Luna">
          <Alegere id="luna" className="w-48" value={n.luna} onChange={(e) => schimba('luna', e.target.value)}>
            {d.luniCalculate.map((l) => <option key={l} value={l}>{numeLuna(l)}</option>)}
          </Alegere>
        </Camp>
        <Camp id="loc" eticheta="Locul de muncă">
          <Alegere id="loc" className="w-64" value={alegere.loc ?? ''} onChange={(e) => schimba('loc', e.target.value)}>
            <option value="">Tot spitalul</option>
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
        <Documente alegere={{ ...alegere, luna: n.luna }} />
      </div>
      <p className="text-sm text-muted-foreground">
        {numeLuna(n.luna)}, {n.filtru.charAt(0).toLowerCase()}{n.filtru.slice(1)}. Din calculul făcut pe{' '}
        <span className="cifre">{formatDataOra(n.dataCalcul)}</span>.
        {d.randuriDeLaInchidere && (
          <>
            {' '}Luna e închisă: nota folosește rândurile de la închidere (
            <span className="cifre">{formatDataOra(d.randuriDeLaInchidere)}</span>); rândurile schimbate după aceea contează din
            luna de lucru.
          </>
        )}
        {d.locuriMunca.length > 1 && !alegere.loc && ' PDF-ul și fișierul Excel au și nota fiecărui loc de muncă.'}
        {nota.isFetching && ' Se actualizează…'}
      </p>

      {n.probleme.length > 0 && (
        <Alert variant="destructive">
          <AlertTitle>Nota nu cuprinde corect toate sumele lunii</AlertTitle>
          <AlertDescription className="space-y-2">
            <ul className="list-disc space-y-1 pl-4">
              {n.probleme.map((p) => <li key={p}>{p}</li>)}
            </ul>
            <Button variant="outline" size="sm" onClick={laRanduri}>Modifică rândurile notei</Button>
          </AlertDescription>
        </Alert>
      )}

      <Table lunga containerClassName="rounded-lg border" aria-label="Nota contabilă">
        <TableHeader>
          <TableRow className="hover:bg-transparent">
            <TableHead className="w-12">Nr.</TableHead>
            <TableHead>Explicații</TableHead>
            <TableHead>Cont debitor</TableHead>
            <TableHead>Cont creditor</TableHead>
            <TableHead>Articol</TableHead>
            <TableHead className="text-right">Lei</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {n.total.linii.map((l) => (
            <TableRow key={l.nr}>
              <TableCell className="cifre text-muted-foreground">{l.nr}</TableCell>
              <TableCell className="whitespace-normal">{l.explicatie}</TableCell>
              <TableCell className="cifre">{l.contDebit}</TableCell>
              <TableCell className="cifre">{l.contCredit}</TableCell>
              <TableCell className="cifre">{l.articolBugetar}</TableCell>
              <TableCell className="cifre text-right">{formatLei(l.suma)}</TableCell>
            </TableRow>
          ))}
        </TableBody>
        <TableFooter>
          <TableRow>
            <TableCell colSpan={5} className="font-semibold">Total</TableCell>
            <TableCell className="cifre text-right font-semibold">{formatLei(n.total.total)}</TableCell>
          </TableRow>
        </TableFooter>
      </Table>
    </>
  )
}

/** Nota aleasă, în PDF (cu semnăturile statului) și în Excel. */
function Documente({ alegere }: { alegere: AlegereRecapitulatie }) {
  const [lucreaza, setLucreaza] = useState<string | null>(null)
  const [eroare, setEroare] = useState<string | null>(null)
  const fisiere: [string, string][] = [
    ['pdf', 'Nota în PDF'],
    ['excel', 'În Excel'],
  ]
  return (
    <div className="ml-auto flex flex-col items-end gap-1">
      <div role="group" aria-label="Nota contabilă tipărită" className="flex flex-wrap gap-2">
        {fisiere.map(([cale, text]) => (
          <Button key={cale} variant="outline" className="h-9" disabled={lucreaza !== null}
            onClick={async () => {
              setEroare(null)
              setLucreaza(cale)
              try {
                await descarca(`/api/spital/luna/nota-contabila/${cale}${parametriRecapitulatie(alegere)}`)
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

// ------------------------------------------------------------------ rândurile notei

function Randuri() {
  const def = useDefinitieNota()
  const poate = poateModificaNota(useEu().data)
  const schimbare = useSchimbareRanduri()

  if (def.error) return <p className="text-destructive">{def.error.message}</p>
  if (!def.data) return <Skeleton className="h-96" aria-busy="true" aria-label="Se încarcă rândurile notei" />
  const d = def.data
  const denumire = new Map(d.sume.map((s) => [s.cod, s.denumire]))

  if (d.randuri.length === 0) {
    return (
      <div className="max-w-2xl space-y-3">
        <p>
          Nota contabilă nu are încă rânduri. Porniți de la șablon: rândurile uzuale ale salariilor, cu conturile din planul
          de conturi al instituțiilor publice. Le puteți modifica apoi după obiceiul spitalului.
        </p>
        {poate ? (
          <Button className="h-9" disabled={schimbare.isPending} onClick={() => schimbare.mutate({ fel: 'sablon' })}>
            {schimbare.isPending ? 'Se pun rândurile…' : 'Pornește de la șablon'}
          </Button>
        ) : (
          <p className="text-sm text-muted-foreground">Rândurile le pune contabilitatea sau salarizarea.</p>
        )}
      </div>
    )
  }

  const textSume = (r: RandNota) => {
    const nume = r.sume.map((c) => denumire.get(c) ?? c)
    return nume.length <= 3 ? nume.join('; ') : `${nume.slice(0, 3).join('; ')} și încă ${nume.length - 3}`
  }
  return (
    <>
      <p className="max-w-3xl text-sm text-muted-foreground">
        Fiecare rând adună sumele alese și le înregistrează pe conturile lui. O sumă poate fi într-un singur rând; ce nu e în
        niciun rând apare ca problemă la nota lunii. Rândurile nu se șterg: unul care nu mai trebuie se scoate din notă. O
        lună închisă își păstrează rândurile de la închidere.
      </p>
      <ListaNomenclator
        randuri={d.randuri}
        coloane={[
          { antet: 'Nr.', cifre: true, valoare: (r) => d.randuri.indexOf(r) + 1 },
          { antet: 'Explicații', valoare: (r) => r.explicatie },
          { antet: 'Cont debitor', valoare: (r) => <span className="cifre">{r.contDebit}</span> },
          { antet: 'Cont creditor', valoare: (r) => <span className="cifre">{r.contCredit}</span> },
          { antet: 'Articol', valoare: (r) => <span className="cifre">{r.articolBugetar}</span> },
          { antet: 'Sumele adunate', valoare: (r) => <span className="text-sm text-muted-foreground">{textSume(r)}</span> },
          { antet: 'În notă', valoare: (r) => (r.activ ? 'Da' : 'Scos') },
          ...(poate
            ? [{
                antet: 'Ordinea',
                valoare: (r: RandNota) => {
                  const i = d.randuri.indexOf(r)
                  return (
                    <span className="flex gap-1">
                      <Button variant="ghost" size="icon-sm" aria-label={`Mută mai sus: ${r.explicatie}`} disabled={i === 0 || schimbare.isPending}
                        onClick={() => schimbare.mutate({ fel: 'muta', id: r.id, sus: true })}><ArrowUp /></Button>
                      <Button variant="ghost" size="icon-sm" aria-label={`Mută mai jos: ${r.explicatie}`}
                        disabled={i === d.randuri.length - 1 || schimbare.isPending}
                        onClick={() => schimbare.mutate({ fel: 'muta', id: r.id, sus: false })}><ArrowDown /></Button>
                    </span>
                  )
                },
              }]
            : []),
        ]}
        gol=""
        textAdauga="Adaugă un rând"
        poateModifica={poate}
        formular={(r, gata) => <FormularRand rand={r} def={d} gata={gata} />}
      />
    </>
  )
}

const ordineGrupe: GrupaSuma[] = ['Venituri', 'Retineri', 'Spital', 'Altele']
const cont = /^\d{3,4}(\.\d{1,4})*$/
const articol = /^\d{2}(\.\d{2}){1,3}$/

function FormularRand({ rand, def, gata }: { rand?: RandNota; def: DefinitieNota; gata: () => void }) {
  const form = useForm({
    defaultValues: {
      explicatie: rand?.explicatie ?? '',
      contDebit: rand?.contDebit ?? '',
      contCredit: rand?.contCredit ?? '',
      articolBugetar: rand?.articolBugetar ?? '',
      sume: rand?.sume ?? ([] as string[]),
      activ: rand?.activ ?? true,
    },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(form, (v) => salveazaRandNota(rand?.id, { ...v, sume: v.sume || [] }), {
    deReincarcat: [['nota-contabila-randuri'], ['nota-contabila']],
    confirmare: rand ? 'Rândul a fost modificat.' : 'Rândul a fost adăugat.',
    dupa: gata,
  })
  const e = form.formState.errors
  // Unde e acum fiecare sumă (în alt rând din notă), ca să se vadă înainte de salvare.
  const inAltRand = new Map<string, string>()
  for (const r of def.randuri) {
    if (r.activ && r.id !== rand?.id) for (const c of r.sume) inAltRand.set(c, r.explicatie)
  }

  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="explicatie" eticheta="Explicația" eroare={e.explicatie?.message} lat>
          <Input id="explicatie" className="h-9" autoFocus aria-invalid={!!e.explicatie}
            {...form.register('explicatie', { required: 'Scrieți explicația rândului.' })} />
        </Camp>
        <Camp id="articolBugetar" eticheta="Articolul bugetar" eroare={e.articolBugetar?.message} explicatie="Ex. 10.01.01; gol dacă nu e cazul.">
          <Input id="articolBugetar" className="h-9 cifre" aria-invalid={!!e.articolBugetar}
            {...form.register('articolBugetar', { validate: (v) => !v.trim() || articol.test(v.trim()) || 'Scrieți articolul ca în clasificație, ex. 10.01.01.' })} />
        </Camp>
        <div className="flex items-end">
          <Bifa id="activ" text="Rândul e în notă" {...form.register('activ')} />
        </div>
        <Camp id="contDebit" eticheta="Contul debitor" eroare={e.contDebit?.message}>
          <Input id="contDebit" className="h-9 cifre" aria-invalid={!!e.contDebit}
            {...form.register('contDebit', { validate: (v) => cont.test(v.trim()) || 'Scrieți contul cu cifre și puncte, ex. 641.00.00.' })} />
        </Camp>
        <Camp id="contCredit" eticheta="Contul creditor" eroare={e.contCredit?.message}>
          <Input id="contCredit" className="h-9 cifre" aria-invalid={!!e.contCredit}
            {...form.register('contCredit', { validate: (v) => cont.test(v.trim()) || 'Scrieți contul cu cifre și puncte, ex. 421.00.00.00.' })} />
        </Camp>
      </GrilaCampuri>

      <fieldset className="space-y-2" aria-describedby={e.sume ? 'sume-eroare' : undefined}>
        <legend className="text-sm font-medium">Sumele pe care le adună rândul</legend>
        {e.sume && <p id="sume-eroare" className="text-sm text-destructive">{e.sume.message}</p>}
        <div className="max-h-[28rem] space-y-4 overflow-y-auto rounded-lg border p-3">
          {ordineGrupe.map((g) => {
            const sume = def.sume.filter((s) => s.grupa === g)
            if (sume.length === 0) return null
            return (
              <div key={g} className="space-y-1">
                <p className="text-sm font-medium text-muted-foreground">{numeGrupa[g]}</p>
                <div className="grid gap-x-6 sm:grid-cols-2">
                  {sume.map((s) => (
                    <Sume key={s.cod} id={`suma-${s.cod}`} text={s.denumire} unde={inAltRand.get(s.cod)}>
                      <input id={`suma-${s.cod}`} type="checkbox" value={s.cod}
                        className="mt-0.5 size-4 shrink-0 rounded accent-primary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
                        {...form.register('sume', { validate: (v) => (v && v.length > 0) || 'Alegeți cel puțin o sumă.' })} />
                    </Sume>
                  ))}
                </div>
              </div>
            )
          })}
        </div>
      </fieldset>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} />
    </form>
  )
}

function Sume({ id, text, unde, children }: { id: string; text: string; unde?: string; children: ReactNode }) {
  return (
    <label htmlFor={id} className="flex cursor-pointer items-start gap-2 py-1 text-sm">
      {children}
      <span>
        {text}
        {unde && <span className="block text-muted-foreground">acum în rândul „{unde}”</span>}
      </span>
    </label>
  )
}
