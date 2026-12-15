import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ArrowLeft } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router'
import { toast } from 'sonner'
import { InputData } from '@/components/data'
import { Alegere, Camp, ProblemeFormular } from '@/components/formular'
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
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { trepteSalariu, useLuna, useNomenclatoare } from '@/lib/angajati'
import { api, EroareApi } from '@/lib/api'
import { formatData, formatLei } from '@/lib/format'
import { numar } from '@/lib/formular'
import { poateScrie, useEu } from '@/lib/sesiune'
import { cn } from '@/lib/utils'

// Indexarea salariilor tarifare: de la o dată, salariul angajaților aleși crește cu un procent sau cu o sumă. Întâi se
// vede lista (cât au, cât vor avea), apoi se aplică pentru cei bifați. Salariul nou se rotunjește în sus, la leu întreg.
// Cu bifa „și salariile funcțiilor”, aceeași creștere se aplică salariilor pe gradații din nomenclatorul de funcții.

interface Rand {
  marca: number
  nume: string
  functie: string
  locMunca: string
  salariuActual: number
  salariuNou: number
  propus: boolean
  posibil: boolean
  motiv: string | null
}

interface FunctieIndexata {
  id: number
  denumire: string
  conducere: boolean
  salariiActuale: number[]
  salariiNoi: number[]
}

interface Rezultat {
  deLa: string
  indexati: number
  totalInainte: number
  totalDupa: number
  functiiIndexate: number
}

/** Salariile completate ale unei funcții, ex. „Bază 4.800, Gradația 1 5.040”. */
function salariiFunctie(conducere: boolean, v: number[]) {
  return trepteSalariu(conducere).filter(([i]) => v[i] > 0).map(([i, n]) => `${n} ${formatLei(v[i])}`).join(', ')
}

const functiiText = (n: number) => (n === 1 ? 'salariile unei funcții' : `salariile a ${n} funcții`)

type Fel = 'procent' | 'suma'

export function Indexare() {
  const scrie = poateScrie(useEu().data)
  const nom = useNomenclatoare().data
  const lunaDeLucru = useLuna().data?.lunaDeLucru
  const [deLa, setDeLa] = useState('')
  const [fel, setFel] = useState<Fel>('procent')
  const [valoare, setValoare] = useState('')
  const [loc, setLoc] = useState('')
  const [functie, setFunctie] = useState('')
  const [siFunctiile, setSiFunctiile] = useState(false)
  const [lista, setLista] = useState<{ cerere: object; randuri: Rand[]; functii: FunctieIndexata[] } | null>(null)
  const [alesi, setAlesi] = useState<Set<number>>(new Set())
  const [greseli, setGreseli] = useState<Record<string, string>>({})
  const [probleme, setProbleme] = useState<string[]>([])
  const [intrebare, setIntrebare] = useState(false)
  const [rezultat, setRezultat] = useState<Rezultat | null>(null)
  const qc = useQueryClient()

  const cerere = () => ({
    deLa: deLa || null,
    procent: fel === 'procent' ? numar(valoare) : null,
    suma: fel === 'suma' ? numar(valoare) : null,
    locMuncaId: loc ? Number(loc) : null,
    functieId: functie ? Number(functie) : null,
    siFunctiile,
  })

  function laEroare(e: Error) {
    if (!(e instanceof EroareApi)) {
      setProbleme([e.message])
      return
    }
    const g: Record<string, string> = {}
    const altele: string[] = []
    for (const [k, m] of Object.entries(e.campuri)) {
      const camp = k.replace(/^date\./i, '').toLowerCase()
      if (['dela', 'procent', 'suma'].includes(camp)) g[camp === 'suma' ? 'procent' : camp] = m.join(' ')
      else altele.push(...m)
    }
    setGreseli(g)
    setProbleme(altele.length > 0 || Object.keys(g).length > 0 ? altele : [e.message])
  }

  const previzualizare = useMutation({
    mutationFn: (c: object) => api.post<{ deLa: string; randuri: Rand[]; functii: FunctieIndexata[] }>('/api/spital/indexare/previzualizare', c),
    onSuccess: (r, c) => {
      setGreseli({})
      setProbleme([])
      setLista({ cerere: c, randuri: r.randuri, functii: r.functii })
      setAlesi(new Set(r.randuri.filter((x) => x.propus).map((x) => x.marca)))
    },
    onError: laEroare,
  })

  const aplicare = useMutation({
    mutationFn: () => api.post<Rezultat>('/api/spital/indexare', { date: lista!.cerere, marci: [...alesi] }),
    onSuccess: async (r) => {
      setRezultat(r)
      setLista(null)
      await Promise.all([['angajati'], ['angajat'], ['stat-de-plata'], ['verificare-luna'], ['inchidere'], ['rezumat'], ['jurnal'], ['nomenclatoare'], ['indexare-ultima']].map((k) => qc.invalidateQueries({ queryKey: k })))
    },
    onError: laEroare,
  })

  const randuri = lista?.randuri ?? []
  const functii = lista?.functii ?? []
  const posibili = randuri.filter((r) => r.posibil)
  const bifati = randuri.filter((r) => alesi.has(r.marca))
  const total = (f: (r: Rand) => number) => bifati.reduce((s, r) => s + f(r), 0)
  const schimbat = () => setLista(null)
  const deIndexat = [
    ...(bifati.length > 0 || functii.length === 0 ? [bifati.length === 1 ? 'un salariu' : `${bifati.length} salarii`] : []),
    ...(functii.length > 0 ? [functiiText(functii.length)] : []),
  ].join(' și ')

  if (!scrie) {
    return (
      <Pagina>
        <p className="text-muted-foreground">Indexarea salariilor o fac administratorul spitalului și salarizarea.</p>
      </Pagina>
    )
  }

  if (rezultat) {
    return (
      <Pagina>
        <Alert>
          <AlertDescription className="space-y-2 text-foreground">
            {rezultat.indexati > 0 && (
              <>
                <p className="font-medium">
                  {rezultat.indexati === 1 ? 'Un salariu a fost indexat' : `${rezultat.indexati} salarii au fost indexate`} de la {formatData(rezultat.deLa)}.
                </p>
                <p className="text-muted-foreground">
                  Totalul salariilor tarifare ale celor indexați: <span className="cifre">{formatLei(rezultat.totalInainte)}</span> lei înainte,{' '}
                  <span className="cifre">{formatLei(rezultat.totalDupa)}</span> lei de acum. Salariul nou se vede în fișa fiecăruia, la
                  „Încadrare și salariu”. Luna trebuie calculată din nou.
                </p>
              </>
            )}
            {rezultat.functiiIndexate > 0 && (
              <p className={cn(rezultat.indexati === 0 ? 'font-medium' : 'text-muted-foreground')}>
                {rezultat.functiiIndexate === 1 ? 'Salariile unei funcții au fost indexate' : `Salariile a ${rezultat.functiiIndexate} funcții au fost indexate`}{' '}
                (Nomenclatoare, Funcții).
              </p>
            )}
          </AlertDescription>
        </Alert>
        <div className="flex gap-3">
          <Link to="/calcul" className={cn(buttonVariants(), 'h-9')}>Calculul lunii</Link>
          <Button variant="outline" className="h-9" onClick={() => setRezultat(null)}>Altă indexare</Button>
        </div>
        <AnulareIndexare />
      </Pagina>
    )
  }

  return (
    <Pagina>
      <AnulareIndexare />
      <p className="max-w-prose text-sm text-muted-foreground">
        Salariul tarifar crește de la data aleasă: fiecare angajat primește o perioadă nouă de salariu, ca la o schimbare din
        fișă. Salariul nou se rotunjește în sus, la leu întreg. Încadrarea și salariul din martie 2018 (baza gărzilor) nu se
        schimbă.
      </p>

      <form
        className="space-y-4 rounded-lg border bg-card p-5"
        noValidate
        onSubmit={(e) => {
          e.preventDefault()
          previzualizare.mutate(cerere())
        }}
      >
        <div className="flex flex-wrap items-start gap-4">
          <Camp id="indexare-de-la" eticheta="De la data" eroare={greseli.dela}>
            <InputData id="indexare-de-la" className="h-9 w-40" value={deLa} aria-invalid={!!greseli.dela}
              placeholder={lunaDeLucru ? formatData(lunaDeLucru) : 'zz.ll.aaaa'}
              onChange={async (e) => { setDeLa(e.target.value); schimbat() }} />
          </Camp>
          <Camp id="indexare-valoare" eticheta={fel === 'procent' ? 'Creșterea (%)' : 'Creșterea (lei)'} eroare={greseli.procent}>
            <div className="flex gap-2">
              <Alegere aria-label="Felul creșterii" className="w-36" value={fel} onChange={(e) => { setFel(e.target.value as Fel); schimbat() }}>
                <option value="procent">Procent</option>
                <option value="suma">Sumă fixă</option>
              </Alegere>
              <Input id="indexare-valoare" className="cifre h-9 w-28 text-right" inputMode="decimal" value={valoare} aria-invalid={!!greseli.procent}
                onChange={(e) => { setValoare(e.target.value); schimbat() }} />
            </div>
          </Camp>
          <Camp id="indexare-loc" eticheta="Locul de muncă">
            <Alegere id="indexare-loc" className="w-56" value={loc} onChange={(e) => { setLoc(e.target.value); schimbat() }}>
              <option value="">Toate</option>
              {nom?.locuriMunca.map((l) => <option key={l.id} value={l.id}>{l.denumire}</option>)}
            </Alegere>
          </Camp>
          <Camp id="indexare-functie" eticheta="Funcția">
            <Alegere id="indexare-functie" className="w-56" value={functie} onChange={(e) => { setFunctie(e.target.value); schimbat() }}>
              <option value="">Toate</option>
              {nom?.functii.map((f) => <option key={f.id} value={f.id}>{f.denumire}</option>)}
            </Alegere>
          </Camp>
        </div>
        <label className="flex items-start gap-2 text-sm">
          <input type="checkbox" className="mt-0.5 size-4 accent-primary" checked={siFunctiile}
            onChange={(e) => { setSiFunctiile(e.target.checked); schimbat() }} />
          <span>
            Indexează și salariile funcțiilor din nomenclator ({functie ? 'doar ale funcției alese' : 'toate funcțiile'})
            <span className="block text-muted-foreground">
              Salariile pe gradații de la Nomenclatoare, Funcții, folosite la verificarea încadrării. Nu au dată: valorile noi se
              folosesc de acum.
            </span>
          </span>
        </label>
        <ProblemeFormular probleme={probleme} />
        <Button type="submit" className="h-9" disabled={previzualizare.isPending}>
          {previzualizare.isPending ? 'Se pregătește lista…' : 'Arată cine se indexează'}
        </Button>
      </form>

      {lista && (
        <>
        {randuri.length === 0 ? (
          <p className="rounded-lg border bg-card p-6 text-center text-muted-foreground">Niciun angajat activ la această dată nu se potrivește alegerii.</p>
        ) : (
            <div className="overflow-hidden rounded-lg border bg-card">
              <Table lunga containerClassName="max-h-[calc(100svh-22rem)]">
                <TableHeader>
                  <TableRow className="hover:bg-transparent">
                    <TableHead className="w-10">
                      <input type="checkbox" aria-label="Toți" className="size-4 accent-primary"
                        checked={posibili.length > 0 && posibili.every((r) => alesi.has(r.marca))}
                        onChange={(e) => setAlesi(new Set(e.target.checked ? posibili.map((r) => r.marca) : []))} />
                    </TableHead>
                    <TableHead className="w-16 text-right">Marca</TableHead>
                    <TableHead>Numele</TableHead>
                    <TableHead>Funcția, locul de muncă</TableHead>
                    <TableHead className="text-right">Salariul acum</TableHead>
                    <TableHead className="text-right">Salariul nou</TableHead>
                    <TableHead className="text-right">Creșterea</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {randuri.map((r) => (
                    <TableRow key={r.marca} className={cn(!alesi.has(r.marca) && 'text-muted-foreground')}>
                      <TableCell>
                        <input type="checkbox" aria-label={`Indexează ${r.nume}`} className="size-4 accent-primary" disabled={!r.posibil}
                          checked={alesi.has(r.marca)}
                          onChange={(e) => setAlesi((s) => {
                            const n = new Set(s)
                            if (e.target.checked) n.add(r.marca)
                            else n.delete(r.marca)
                            return n
                          })} />
                      </TableCell>
                      <TableCell className="cifre text-right">{r.marca}</TableCell>
                      <TableCell className="whitespace-normal">
                        <div className="font-medium">{r.nume}</div>
                        {r.motiv && <div className="text-xs text-muted-foreground">{r.motiv}</div>}
                      </TableCell>
                      <TableCell className="whitespace-normal">{[r.functie, r.locMunca].filter(Boolean).join(', ')}</TableCell>
                      <TableCell className="cifre text-right">{formatLei(r.salariuActual)}</TableCell>
                      <TableCell className="cifre text-right font-medium">{r.posibil ? formatLei(r.salariuNou) : ''}</TableCell>
                      <TableCell className="cifre text-right">{r.posibil ? formatLei(r.salariuNou - r.salariuActual) : ''}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
                <TableFooter>
                  <TableRow>
                    <TableCell />
                    <TableCell />
                    <TableCell colSpan={2} className="font-semibold">Bifați: {bifati.length} din {randuri.length}</TableCell>
                    <TableCell className="cifre text-right font-semibold">{formatLei(total((r) => r.salariuActual))}</TableCell>
                    <TableCell className="cifre text-right font-semibold">{formatLei(total((r) => r.salariuNou))}</TableCell>
                    <TableCell className="cifre text-right font-semibold">{formatLei(total((r) => r.salariuNou - r.salariuActual))}</TableCell>
                  </TableRow>
                </TableFooter>
              </Table>
            </div>
        )}
        {(lista.cerere as { siFunctiile?: boolean }).siFunctiile && (
          functii.length === 0 ? (
            <p className="text-sm text-muted-foreground">
              {functie ? 'Funcția aleasă nu are' : 'Nicio funcție nu are'} salariile completate la Nomenclatoare, Funcții; nu se indexează nicio funcție.
            </p>
          ) : (
            <section className="space-y-2">
              <h2 className="text-lg font-semibold">Salariile funcțiilor ({functii.length})</h2>
              <div className="overflow-hidden rounded-lg border bg-card">
                <Table containerClassName="max-h-80">
                  <TableHeader>
                    <TableRow className="hover:bg-transparent">
                      <TableHead>Funcția</TableHead>
                      <TableHead>Salariile acum (lei)</TableHead>
                      <TableHead>Salariile noi (lei)</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {functii.map((f) => (
                      <TableRow key={f.id}>
                        <TableCell className="whitespace-normal font-medium">{f.denumire}</TableCell>
                        <TableCell className="cifre whitespace-normal">{salariiFunctie(f.conducere, f.salariiActuale)}</TableCell>
                        <TableCell className="cifre whitespace-normal">{salariiFunctie(f.conducere, f.salariiNoi)}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </div>
            </section>
          )
        )}
        {(randuri.length > 0 || functii.length > 0) && (
          <div className="flex items-center gap-3">
            <Button className="h-9" disabled={(bifati.length === 0 && functii.length === 0) || aplicare.isPending} onClick={() => setIntrebare(true)}>
              {aplicare.isPending ? 'Se indexează…' : `Indexează ${deIndexat}`}
            </Button>
            {randuri.length > 0 && <span className="text-sm text-muted-foreground">Cei nebifați nu se schimbă.</span>}
          </div>
        )}
        </>
      )}

      <AlertDialog open={intrebare} onOpenChange={setIntrebare}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Indexați {deIndexat}?</AlertDialogTitle>
            <AlertDialogDescription>
              {bifati.length > 0 && (
                <>
                  De la {formatData(deLa)}, salariile tarifare cresc cu {fel === 'procent' ? `${valoare}%` : `${valoare} lei`}: în total de la{' '}
                  {formatLei(total((r) => r.salariuActual))} la {formatLei(total((r) => r.salariuNou))} lei.{' '}
                </>
              )}
              {functii.length > 0 && (
                <>
                  {bifati.length > 0 ? 'Cresc și' : `Cresc cu ${fel === 'procent' ? `${valoare}%` : `${valoare} lei`}`} {functiiText(functii.length)} din
                  nomenclator, de acum.{' '}
                </>
              )}
              Schimbarea rămâne în jurnalul modificărilor. Cât luna e deschisă, indexarea se poate anula de pe această pagină
              („Anulează indexarea”), dacă salariile nu s-au mai schimbat între timp.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Nu indexez</AlertDialogCancel>
            <AlertDialogAction onClick={() => { setIntrebare(false); aplicare.mutate() }}>Indexează</AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </Pagina>
  )
}

interface UltimaIndexare {
  id: number
  data: string
  utilizator: string
  deLa: string
  descriere: string
  poateAnula: boolean
  motiv: string | null
}

/** Ultima indexare, cu „Anulează indexarea” (auditul, U9): salariile revin la cele de dinainte, cât luna e deschisă. */
function AnulareIndexare() {
  const qc = useQueryClient()
  const ultima = useQuery({
    queryKey: ['indexare-ultima'],
    queryFn: () => api.get<{ indexare: UltimaIndexare | null }>('/api/spital/indexare/ultima'),
  })
  const [intrebare, setIntrebare] = useState(false)
  const anulare = useMutation({
    mutationFn: (id: number) => api.post(`/api/spital/indexare/${id}/anulare`),
    onSuccess: async () => {
      setIntrebare(false)
      toast.success('Indexarea a fost anulată; salariile au revenit la cele de dinainte. Luna trebuie calculată din nou.')
      await Promise.all([['angajati'], ['angajat'], ['stat-de-plata'], ['verificare-luna'], ['inchidere'], ['rezumat'], ['jurnal'], ['nomenclatoare'], ['indexare-ultima']].map((k) => qc.invalidateQueries({ queryKey: k })))
    },
    onError: () => setIntrebare(false),
  })
  const x = ultima.data?.indexare
  if (!x) return null
  return (
    <section className="space-y-2 rounded-lg border bg-card p-4 text-sm" aria-label="Ultima indexare">
      <p>
        Ultima indexare: {x.descriere} (făcută pe {formatData(x.data.slice(0, 10))} de {x.utilizator || 'program'}).
      </p>
      {anulare.isError && <p className="text-destructive">{anulare.error.message}</p>}
      {x.poateAnula ? (
        <Button variant="outline" className="h-9" disabled={anulare.isPending} onClick={() => setIntrebare(true)}>
          Anulează indexarea
        </Button>
      ) : (
        <p className="text-muted-foreground">{x.motiv}</p>
      )}
      <AlertDialog open={intrebare} onOpenChange={(d) => !d && !anulare.isPending && setIntrebare(false)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Anulați indexarea?</AlertDialogTitle>
            <AlertDialogDescription>
              {x.descriere}. Salariile tarifare ale acestor angajați (și salariile funcțiilor, dacă au fost indexate) revin la
              cele de dinainte. Anularea rămâne în jurnalul modificărilor.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={anulare.isPending}>Nu anulez</AlertDialogCancel>
            <AlertDialogAction
              disabled={anulare.isPending}
              onClick={(e) => {
                e.preventDefault()
                anulare.mutate(x.id)
              }}
            >
              {anulare.isPending ? 'Se anulează…' : 'Anulează indexarea'}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  )
}

function Pagina({ children }: { children: React.ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-5">
      <Link to="/angajati" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground">
        <ArrowLeft className="size-4" />
        Angajați
      </Link>
      <header className="space-y-1">
        <h1 className="text-3xl">Indexarea salariilor</h1>
        <p className="text-muted-foreground">Creșterea salariilor tarifare de la o dată, pentru mai mulți angajați odată</p>
      </header>
      {children}
    </div>
  )
}
