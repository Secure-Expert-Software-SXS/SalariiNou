import { useMutation, useQueryClient } from '@tanstack/react-query'
import { ArrowLeft } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router'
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
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useLuna, useNomenclatoare } from '@/lib/angajati'
import { api, EroareApi } from '@/lib/api'
import { formatData, formatLei } from '@/lib/format'
import { poateScrie, useEu } from '@/lib/sesiune'
import { cn } from '@/lib/utils'

// Verificarea încadrării: salariul tarifar al fiecărui angajat față de salariul stabilit în nomenclator pentru funcția
// și gradația lui (la conducere, gradul). Pentru cei bifați, salariul devine cel al funcției de la data verificării.

type Stare = 'Corect' | 'MaiMic' | 'MaiMare' | 'Neverificat'

interface Rand {
  marca: number
  nume: string
  functie: string
  locMunca: string
  treapta: string
  jumatateNorma: boolean
  salariuActual: number
  salariuFunctie: number
  stare: Stare
  propus: boolean
  posibil: boolean
  motiv: string | null
}

interface Rezultat {
  deLa: string
  modificati: number
  totalInainte: number
  totalDupa: number
}

type Vedere = 'deVazut' | 'toti'

export function Incadrare() {
  const scrie = poateScrie(useEu().data)
  const nom = useNomenclatoare().data
  const lunaDeLucru = useLuna().data?.lunaDeLucru
  const [deLaAles, setDeLa] = useState<string | null>(null)
  const deLa = deLaAles ?? lunaDeLucru ?? ''
  const [loc, setLoc] = useState('')
  const [functie, setFunctie] = useState('')
  const [vedere, setVedere] = useState<Vedere>('deVazut')
  const [lista, setLista] = useState<{ cerere: object; randuri: Rand[] } | null>(null)
  const [alesi, setAlesi] = useState<Set<number>>(new Set())
  const [greseala, setGreseala] = useState<string>()
  const [probleme, setProbleme] = useState<string[]>([])
  const [intrebare, setIntrebare] = useState(false)
  const [rezultat, setRezultat] = useState<Rezultat | null>(null)
  const qc = useQueryClient()

  function laEroare(e: Error) {
    if (!(e instanceof EroareApi)) {
      setProbleme([e.message])
      return
    }
    const deLaGresit = Object.entries(e.campuri).find(([k]) => k.replace(/^filtru\./i, '').toLowerCase() === 'dela')
    const altele = Object.entries(e.campuri).filter(([k]) => k.replace(/^filtru\./i, '').toLowerCase() !== 'dela').flatMap(([, m]) => m)
    setGreseala(deLaGresit?.[1].join(' '))
    setProbleme(altele.length > 0 || deLaGresit ? altele : [e.message])
  }

  const verificare = useMutation({
    mutationFn: (c: object) => api.post<{ deLa: string; randuri: Rand[] }>('/api/spital/incadrare/verificare', c),
    onSuccess: (r, c) => {
      setGreseala(undefined)
      setProbleme([])
      setLista({ cerere: c, randuri: r.randuri })
      setAlesi(new Set(r.randuri.filter((x) => x.propus).map((x) => x.marca)))
    },
    onError: laEroare,
  })

  const aplicare = useMutation({
    mutationFn: () => api.post<Rezultat>('/api/spital/incadrare', { filtru: lista!.cerere, marci: [...alesi] }),
    onSuccess: async (r) => {
      setRezultat(r)
      setLista(null)
      await Promise.all([['angajati'], ['angajat'], ['stat-de-plata'], ['verificare-luna'], ['inchidere'], ['rezumat'], ['jurnal']].map((k) => qc.invalidateQueries({ queryKey: k })))
    },
    onError: laEroare,
  })

  const toate = lista?.randuri ?? []
  const randuri = vedere === 'toti' ? toate : toate.filter((r) => r.stare !== 'Corect')
  const posibili = randuri.filter((r) => r.posibil)
  const bifati = toate.filter((r) => alesi.has(r.marca))
  const total = (f: (r: Rand) => number) => bifati.reduce((s, r) => s + f(r), 0)
  const cati = (s: Stare) => toate.filter((r) => r.stare === s).length
  const schimbat = () => setLista(null)

  if (!scrie) {
    return (
      <Pagina>
        <p className="text-muted-foreground">Verificarea încadrării o fac administratorul spitalului și salarizarea.</p>
      </Pagina>
    )
  }

  if (rezultat) {
    return (
      <Pagina>
        <Alert>
          <AlertDescription className="space-y-2 text-foreground">
            <p className="font-medium">
              {rezultat.modificati === 1 ? 'Un angajat are' : `${rezultat.modificati} angajați au`} salariul funcției de la {formatData(rezultat.deLa)}.
            </p>
            <p className="text-muted-foreground">
              Totalul salariilor tarifare ale celor schimbați: <span className="cifre">{formatLei(rezultat.totalInainte)}</span> lei înainte,{' '}
              <span className="cifre">{formatLei(rezultat.totalDupa)}</span> lei de acum. Salariul nou se vede în fișa fiecăruia, la
              „Încadrare și salariu”. Luna trebuie calculată din nou.
            </p>
          </AlertDescription>
        </Alert>
        <div className="flex gap-3">
          <Link to="/calcul" className={cn(buttonVariants(), 'h-9')}>Calculul lunii</Link>
          <Button variant="outline" className="h-9" onClick={() => setRezultat(null)}>Altă verificare</Button>
        </div>
      </Pagina>
    )
  }

  return (
    <Pagina>
      <p className="max-w-prose text-sm text-muted-foreground">
        Salariul tarifar al fiecărui angajat se compară cu salariul stabilit pentru funcția și gradația lui (la conducere, gradul
        lui), la Nomenclatoare, Funcții; la cei cu salariul pentru 4 ore, cu jumătate din el. Pentru cei bifați, salariul devine
        cel al funcției de la data aleasă.
      </p>

      <form
        className="space-y-4 rounded-lg border bg-card p-5"
        noValidate
        onSubmit={(e) => {
          e.preventDefault()
          verificare.mutate({ deLa: deLa || null, locMuncaId: loc ? Number(loc) : null, functieId: functie ? Number(functie) : null })
        }}
      >
        <div className="flex flex-wrap items-start gap-4">
          <Camp id="incadrare-de-la" eticheta="La data" eroare={greseala}>
            <InputData id="incadrare-de-la" className="h-9 w-40" value={deLa} aria-invalid={!!greseala}
              onChange={async (e) => { setDeLa(e.target.value); schimbat() }} />
          </Camp>
          <Camp id="incadrare-loc" eticheta="Locul de muncă">
            <Alegere id="incadrare-loc" className="w-56" value={loc} onChange={(e) => { setLoc(e.target.value); schimbat() }}>
              <option value="">Toate</option>
              {nom?.locuriMunca.map((l) => <option key={l.id} value={l.id}>{l.denumire}</option>)}
            </Alegere>
          </Camp>
          <Camp id="incadrare-functie" eticheta="Funcția">
            <Alegere id="incadrare-functie" className="w-56" value={functie} onChange={(e) => { setFunctie(e.target.value); schimbat() }}>
              <option value="">Toate</option>
              {nom?.functii.map((f) => <option key={f.id} value={f.id}>{f.denumire}</option>)}
            </Alegere>
          </Camp>
        </div>
        <ProblemeFormular probleme={probleme} />
        <Button type="submit" className="h-9" disabled={verificare.isPending}>
          {verificare.isPending ? 'Se verifică…' : 'Verifică încadrarea'}
        </Button>
      </form>

      {lista && (
        toate.length === 0 ? (
          <p className="rounded-lg border bg-card p-6 text-center text-muted-foreground">Niciun angajat activ la această dată nu se potrivește alegerii.</p>
        ) : (
          <>
            <div className="flex flex-wrap items-center justify-between gap-3">
              <p aria-live="polite">
                Din {toate.length} {toate.length === 1 ? 'angajat' : 'angajați'}: {cati('Corect')} cu salariul funcției, {cati('MaiMic')} cu
                salariul mai mic, {cati('MaiMare')} cu salariul mai mare, {cati('Neverificat')} care nu se pot verifica.
              </p>
              <Alegere aria-label="Ce se arată" className="w-80" value={vedere} onChange={(e) => setVedere(e.target.value as Vedere)}>
                <option value="deVazut">Doar cei care nu au salariul funcției</option>
                <option value="toti">Toți angajații</option>
              </Alegere>
            </div>
            {randuri.length === 0 ? (
              <p className="rounded-lg border bg-card p-6 text-center text-muted-foreground">Toți au salariul funcției.</p>
            ) : (
              <div className="overflow-hidden rounded-lg border bg-card">
                <Table lunga containerClassName="max-h-[calc(100svh-24rem)]">
                  <TableHeader>
                    <TableRow className="hover:bg-transparent">
                      <TableHead className="w-10">
                        <input type="checkbox" aria-label="Toți" className="size-4 accent-primary" disabled={posibili.length === 0}
                          checked={posibili.length > 0 && posibili.every((r) => alesi.has(r.marca))}
                          onChange={(e) => setAlesi(new Set(e.target.checked ? posibili.map((r) => r.marca) : []))} />
                      </TableHead>
                      <TableHead className="w-16 text-right">Marca</TableHead>
                      <TableHead>Numele</TableHead>
                      <TableHead>Funcția, gradația</TableHead>
                      <TableHead className="text-right">Salariul acum</TableHead>
                      <TableHead className="text-right">Salariul funcției</TableHead>
                      <TableHead className="text-right">Diferența</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {randuri.map((r) => (
                      <TableRow key={r.marca} className={cn(!alesi.has(r.marca) && 'text-muted-foreground')}>
                        <TableCell>
                          <input type="checkbox" aria-label={`Salariul funcției pentru ${r.nume}`} className="size-4 accent-primary" disabled={!r.posibil}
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
                        <TableCell className="whitespace-normal">
                          <div>{[r.functie, r.treapta].filter(Boolean).join(', ')}{r.jumatateNorma && ' (4 ore)'}</div>
                          {r.locMunca && <div className="text-xs text-muted-foreground">{r.locMunca}</div>}
                        </TableCell>
                        <TableCell className="cifre text-right">{formatLei(r.salariuActual)}</TableCell>
                        <TableCell className="cifre text-right font-medium">{r.salariuFunctie ? formatLei(r.salariuFunctie) : ''}</TableCell>
                        <TableCell className={cn('cifre text-right', r.stare === 'MaiMic' && 'font-medium text-primary')}>
                          {r.salariuFunctie ? diferenta(r.salariuFunctie - r.salariuActual) : ''}
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                  <TableFooter>
                    <TableRow>
                      <TableCell />
                      <TableCell />
                      <TableCell colSpan={2} className="font-semibold">Bifați: {bifati.length}</TableCell>
                      <TableCell className="cifre text-right font-semibold">{formatLei(total((r) => r.salariuActual))}</TableCell>
                      <TableCell className="cifre text-right font-semibold">{formatLei(total((r) => r.salariuFunctie))}</TableCell>
                      <TableCell className="cifre text-right font-semibold">{diferenta(total((r) => r.salariuFunctie - r.salariuActual))}</TableCell>
                    </TableRow>
                  </TableFooter>
                </Table>
              </div>
            )}
            <div className="flex items-center gap-3">
              <Button className="h-9" disabled={bifati.length === 0 || aplicare.isPending} onClick={() => setIntrebare(true)}>
                {aplicare.isPending ? 'Se schimbă salariile…' : `Pune salariul funcției la ${bifati.length === 1 ? 'un angajat' : `${bifati.length} angajați`}`}
              </Button>
              <span className="text-sm text-muted-foreground">Cei nebifați nu se schimbă.</span>
            </div>
          </>
        )
      )}

      <AlertDialog open={intrebare} onOpenChange={setIntrebare}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Puneți salariul funcției la {bifati.length === 1 ? 'un angajat' : `${bifati.length} angajați`}?</AlertDialogTitle>
            <AlertDialogDescription>
              De la {formatData(deLa)}, salariul lor tarifar devine cel al funcției: în total de la {formatLei(total((r) => r.salariuActual))} la{' '}
              {formatLei(total((r) => r.salariuFunctie))} lei. Schimbarea rămâne în jurnalul modificărilor; un salariu greșit se
              corectează din fișa angajatului.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Nu schimb</AlertDialogCancel>
            <AlertDialogAction onClick={() => { setIntrebare(false); aplicare.mutate() }}>Pune salariul funcției</AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </Pagina>
  )
}

/** „+300” sau „−120”, cu semnul scris (0 fără semn). */
function diferenta(d: number): string {
  return d > 0 ? `+${formatLei(d)}` : d < 0 ? `−${formatLei(-d)}` : '0'
}

function Pagina({ children }: { children: React.ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-5">
      <Link to="/angajati" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground">
        <ArrowLeft className="size-4" />
        Angajați
      </Link>
      <header className="space-y-1">
        <h1 className="text-3xl">Verificarea încadrării</h1>
        <p className="text-muted-foreground">Salariul fiecărui angajat față de cel stabilit pentru funcția și gradația lui</p>
      </header>
      {children}
    </div>
  )
}
