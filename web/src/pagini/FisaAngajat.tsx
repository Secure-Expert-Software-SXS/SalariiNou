import { ArrowLeft, History, Pencil } from 'lucide-react'
import { type ReactNode, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { Badge } from '@/components/ui/badge'
import { Button, buttonVariants } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import {
  type FisaAngajat as Fisa,
  type Nomenclatoare,
  denumire,
  numeCategorieOug63,
  numeFelContract,
  numeRuda,
  useFisa,
  useLuna,
  useNomenclatoare,
} from '@/lib/angajati'
import { EroareApi } from '@/lib/api'
import { formatData, formatLei } from '@/lib/format'
import { poateScrie, useEu } from '@/lib/sesiune'
import { cn } from '@/lib/utils'
import { CorectareVechime } from './fisa/CorectareVechime'
import { EditareContract } from './fisa/EditareContract'
import { EditarePersonale } from './fisa/EditarePersonale'
import { Fluturasi } from './fisa/Fluturasi'
import { Incetare } from './fisa/Incetare'
import { SchimbareIncadrare } from './fisa/SchimbareIncadrare'
import { SporuriFisa } from './fisa/SporuriFisa'
import { revino } from '@/lib/tastatura'

const sectiuni = [
  { cheie: 'personale', text: 'Date personale' },
  { cheie: 'contract', text: 'Contract' },
  { cheie: 'incadrare', text: 'Încadrare și salariu' },
  { cheie: 'sporuri', text: 'Sporuri' },
  { cheie: 'vechime', text: 'Vechime' },
  { cheie: 'fluturasi', text: 'Fluturași' },
] as const

/** Ce formular e deschis în fișă (unul singur odată). */
type Editare = 'personale' | 'contract' | 'incadrare' | 'vechime' | 'incetare' | null

/** Fișa unui angajat (un contract, după marcă): datele, pe secțiuni; secțiunea deschisă stă în adresă. */
export function FisaAngajat() {
  const marca = Number(useParams().marca)
  const [parametri, setParametri] = useSearchParams()
  const sectiune = parametri.get('sectiune') ?? 'personale'
  const fisa = useFisa(marca)
  const nom = useNomenclatoare()
  const luna = useLuna()
  const scrie = poateScrie(useEu().data)
  const [editare, setEditare] = useState<Editare>(null)
  // După salvare sau „Renunță”, cursorul se întoarce pe butonul care a deschis formularul (auditul, U5).
  const gata = () => {
    if (editare) revino(`fisa-${editare}`)
    setEditare(null)
  }
  // Formularul nesalvat al altei secțiuni se închide la schimbarea secțiunii (după confirmare, dacă avea date nesalvate).
  const [sectiuneaFormularului, setSectiuneaFormularului] = useState(sectiune)
  if (sectiuneaFormularului !== sectiune) {
    setSectiuneaFormularului(sectiune)
    if (editare !== 'incetare') setEditare(null)
  }
  // Butonul care deschide un formular; nu apare cât timp alt formular e deschis.
  const modifica = (ce: Exclude<Editare, null>, text = 'Modifică') =>
    scrie && editare === null ? (
      <Button variant="outline" size="sm" data-revenire={`fisa-${ce}`} onClick={() => setEditare(ce)}>
        <Pencil />
        {text}
      </Button>
    ) : null

  if (fisa.isError) {
    // Marca greșită: API-ul răspunde cu cererea invalidă (400) sau „nu există” (404).
    const lipsa = fisa.error instanceof EroareApi && (fisa.error.status === 400 || fisa.error.status === 404)
    return (
      <Pagina>
        <h1 className="text-3xl">{lipsa ? `Marca ${marca} nu există` : 'Fișa nu s-a putut încărca'}</h1>
        <p className="text-muted-foreground">{lipsa ? 'Verificați marca sau căutați angajatul în listă.' : fisa.error.message}</p>
        {!lipsa && <Button variant="outline" onClick={() => void fisa.refetch()}>Încearcă din nou</Button>}
      </Pagina>
    )
  }
  if (!fisa.data) {
    return (
      <Pagina>
        <div className="space-y-2" aria-busy="true" aria-label="Se încarcă fișa">
          <Skeleton className="h-8 w-72" />
          <Skeleton className="h-5 w-96" />
          <Skeleton className="mt-6 h-64" />
        </div>
      </Pagina>
    )
  }

  const f = fisa.data
  const p = f.persoana
  const curenta = f.incadrari.at(-1)
  const plecat = f.contract.dataIncetare !== null
  return (
    <Pagina>
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div className="space-y-2">
          <div className="flex flex-wrap items-center gap-3">
            <h1 className="text-3xl">
              {p.nume} {p.prenume}
            </h1>
            {plecat ? (
              <Badge variant="secondary">Plecat la {formatData(f.contract.dataIncetare)}</Badge>
            ) : (
              <Badge>Activ</Badge>
            )}
          </div>
          <p className="text-muted-foreground">
            <span className="cifre">Marca {f.marca}</span>
            {curenta && `, ${curenta.functie}`}
            {curenta?.locMuncaId && `, ${denumire(nom.data?.locuriMunca, curenta.locMuncaId)}`}
          </p>
        </div>
        {scrie && (
          <div className="flex flex-wrap gap-2">
            <Link to={`/jurnal?marca=${f.marca}`} className={cn(buttonVariants({ variant: 'ghost' }), 'h-9')}>
              <History />
              Istoricul modificărilor
            </Link>
            {editare === null && (
              <Button variant="outline" className="h-9" data-revenire="fisa-incetare" onClick={() => setEditare('incetare')}>
                {plecat ? 'Modifică plecarea' : 'Încetează contractul'}
              </Button>
            )}
          </div>
        )}
      </header>

      {editare === 'incetare' && <Incetare f={f} gata={gata} />}

      <Tabs
        value={sectiune}
        onValueChange={(v) => {
          // Formularul nesalvat al altei secțiuni se închide la schimbarea secțiunii.
          // Formularul deschis se închide abia după ce secțiunea chiar s-a schimbat (cu date nesalvate se întreabă întâi).
          setParametri({ sectiune: String(v) }, { replace: true })
        }}
        className="gap-4"
      >
        <TabsList>
          {sectiuni.map((s) => (
            <TabsTrigger key={s.cheie} value={s.cheie}>
              {s.text}
            </TabsTrigger>
          ))}
        </TabsList>
        <TabsContent value="personale">
          {editare === 'personale' ? (
            <Panou titlu="Modificarea datelor personale">
              <EditarePersonale p={p} nom={nom.data} gata={gata} />
            </Panou>
          ) : (
            <DatePersonale f={f} nom={nom.data} actiune={modifica('personale')} />
          )}
        </TabsContent>
        <TabsContent value="contract">
          {editare === 'contract' ? (
            <Panou titlu="Modificarea contractului">
              <EditareContract marca={f.marca} c={f.contract} nom={nom.data} gata={gata} />
            </Panou>
          ) : (
            <DateContract f={f} nom={nom.data} actiune={modifica('contract')} />
          )}
        </TabsContent>
        <TabsContent value="incadrare">
          {editare === 'incadrare' && (
            <Panou titlu="Schimbarea încadrării sau a salariului">
              <SchimbareIncadrare f={f} nom={nom.data} lunaDeLucru={luna.data?.lunaDeLucru} gata={gata} />
            </Panou>
          )}
          <Incadrare f={f} nom={nom.data} actiune={modifica('incadrare', 'Schimbă încadrarea sau salariul')} />
        </TabsContent>
        <TabsContent value="sporuri">
          <SporuriFisa f={f} nom={nom.data} poateModifica={scrie && editare === null} />
        </TabsContent>
        <TabsContent value="vechime">
          {editare === 'vechime' ? (
            <Panou titlu="Corectarea vechimii">
              <CorectareVechime marca={f.marca} v={f.vechime} gata={gata} />
            </Panou>
          ) : (
            <Panou actiune={modifica('vechime', 'Corectează')}>
              <Campuri>
                <Camp eticheta="Vechime în muncă">
                  <span className="cifre">
                    {f.vechime.ani} ani, {f.vechime.luni} luni, {f.vechime.zile} zile
                  </span>
                </Camp>
                <Camp eticheta="La data">{formatData(f.vechime.laData)}</Camp>
              </Campuri>
              <p className="mt-4 max-w-prose text-sm text-muted-foreground">
                Vechimea crește singură la închiderea fiecărei luni, cu zilele lucrate în acea lună.
              </p>
            </Panou>
          )}
        </TabsContent>
        <TabsContent value="fluturasi">
          <Fluturasi marca={f.marca} />
        </TabsContent>
      </Tabs>
    </Pagina>
  )
}

function DatePersonale({ f, nom, actiune }: { f: Fisa; nom?: Nomenclatoare; actiune?: ReactNode }) {
  const p = f.persoana
  const adresa = [
    p.strada && `str. ${p.strada}`,
    p.numar && `nr. ${p.numar}`,
    p.bloc && `bl. ${p.bloc}`,
    p.scara && `sc. ${p.scara}`,
    p.etaj && `et. ${p.etaj}`,
    p.apartament && `ap. ${p.apartament}`,
    p.localitate,
    p.judet && `jud. ${p.judet}`,
  ]
    .filter(Boolean)
    .join(', ')
  const act = [p.serieActIdentitate, p.actEliberatDe && `eliberat de ${p.actEliberatDe}`, p.dataActIdentitate && `la ${formatData(p.dataActIdentitate)}`]
    .filter(Boolean)
    .join(', ')
  return (
    <div className="space-y-4">
      <Panou actiune={actiune}>
        <Campuri>
          <Camp eticheta="CNP"><span className="cifre">{p.cnp}</span></Camp>
          <Camp eticheta="Data nașterii">{formatData(p.dataNasterii)}</Camp>
          <Camp eticheta="Nume">{p.nume}</Camp>
          <Camp eticheta="Prenume">{p.prenume}</Camp>
          <Camp eticheta="Inițiala tatălui">{p.initiala}</Camp>
          <Camp eticheta="Nume anterior">{p.numeAnterior}</Camp>
          <Camp eticheta="Act de identitate" lat>{act}</Camp>
          <Camp eticheta="Adresa" lat>{adresa}</Camp>
          <Camp eticheta="Telefon">{p.telefon}</Camp>
          <Camp eticheta="Pensionar">{!p.pensionar ? 'Nu' : p.pensieLimitaVarsta ? 'Pensie pentru limită de vârstă' : 'Alt fel de pensie'}</Camp>
          <Camp eticheta="Elev sau student">{p.elevStudent ? 'Da' : 'Nu'}</Camp>
          <Camp eticheta="Grad de handicap">{p.gradHandicapId ? denumire(nom?.gradeHandicap, p.gradHandicapId) : 'Nu are'}</Camp>
        </Campuri>
      </Panou>
      <Panou titlu="Persoane în întreținere">
        {p.persoaneIntretinere.length === 0 ? (
          <p className="text-sm text-muted-foreground">Nicio persoană în întreținere.</p>
        ) : (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Nume și prenume</TableHead>
                <TableHead>CNP</TableHead>
                <TableHead>Rudă</TableHead>
                <TableHead>În întreținere</TableHead>
                <TableHead>La școală</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {p.persoaneIntretinere.map((x) => (
                <TableRow key={x.id}>
                  <TableCell>{x.nume} {x.prenume}</TableCell>
                  <TableCell className="cifre">{x.cnp}</TableCell>
                  <TableCell>{numeRuda[x.ruda]}</TableCell>
                  <TableCell>{x.inIntretinere ? 'Da' : 'Nu'}</TableCell>
                  <TableCell>{x.laScoala ? 'Da' : 'Nu'}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </Panou>
    </div>
  )
}

function DateContract({ f, nom, actiune }: { f: Fisa; nom?: Nomenclatoare; actiune?: ReactNode }) {
  const c = f.contract
  return (
    <div className="space-y-4">
      <Panou actiune={actiune}>
        <Campuri>
          <Camp eticheta="Număr contract"><span className="cifre">{c.nrContract || ''}</span></Camp>
          <Camp eticheta="Fel">{numeFelContract[c.fel]}</Camp>
          <Camp eticheta="Loc de muncă">{c.locDeMuncaPrincipal ? 'Principal (cu deducere personală)' : 'Secundar (cumul)'}</Camp>
          <Camp eticheta="Durata">{c.temporar ? 'Determinată' : 'Nedeterminată'}</Camp>
          <Camp eticheta="Data angajării">{formatData(c.dataAngajare)}</Camp>
          <Camp eticheta="Data încetării">{formatData(c.dataIncetare)}</Camp>
          <Camp eticheta="Sursa de finanțare">{c.sursaFinantare}</Camp>
          <Camp eticheta="Casa de sănătate">
            {c.casaAsigurari ? (nom?.caseSanatate.find((x) => x.cod === c.casaAsigurari)?.denumire ?? c.casaAsigurari) : 'Necompletată'}
          </Camp>
          <Camp eticheta="Banca">{c.banca}</Camp>
          <Camp eticheta="Cont sau card"><span className="cifre">{c.contBancar}</span></Camp>
          <Camp eticheta="Sindicat">{c.sindicatId ? denumire(nom?.sindicate, c.sindicatId) : 'Nu e membru'}</Camp>
          <Camp eticheta="Scutiri">{[c.faraImpozit && 'fără impozit', c.faraBonuri && 'fără bonuri'].filter(Boolean).join(', ') || 'Niciuna'}</Camp>
        </Campuri>
      </Panou>
      {f.alteContracte.length > 0 && (
        <Panou titlu="Alte contracte ale aceleiași persoane">
          <ul className="space-y-1 text-sm">
            {f.alteContracte.map((a) => (
              <li key={a.marca}>
                <Link to={`/angajati/${a.marca}?sectiune=contract`} className="font-medium text-primary underline-offset-4 hover:underline">
                  Marca {a.marca}
                </Link>
                {`, ${numeFelContract[a.fel].toLowerCase()}, din ${formatData(a.dataAngajare)}`}
                {a.dataIncetare && `, plecat la ${formatData(a.dataIncetare)}`}
              </li>
            ))}
          </ul>
        </Panou>
      )}
    </div>
  )
}

function Incadrare({ f, nom, actiune }: { f: Fisa; nom?: Nomenclatoare; actiune?: ReactNode }) {
  return (
    <div className="space-y-4">
      <Panou titlu="Încadrări" actiune={actiune}>
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>De la</TableHead>
              <TableHead>Până la</TableHead>
              <TableHead>Funcția</TableHead>
              <TableHead>Locul de muncă</TableHead>
              <TableHead>Program</TableHead>
              <TableHead>Gradația</TableHead>
              <TableHead>Categoria OUG 63/2023</TableHead>
              <TableHead className="text-right">Salariul din martie 2018</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {[...f.incadrari].reverse().map((i) => (
              <TableRow key={i.id}>
                <TableCell className="cifre">{formatData(i.deLa)}</TableCell>
                <TableCell className="cifre">{formatData(i.panaLa) || 'în prezent'}</TableCell>
                <TableCell>
                  {i.functie}
                  {(i.grad || i.specialitate) && (
                    <span className="block text-muted-foreground">{[i.grad, i.specialitate].filter(Boolean).join(', ')}</span>
                  )}
                </TableCell>
                <TableCell>
                  {denumire(nom?.locuriMunca, i.locMuncaId)}
                  {i.conditiiMunca !== 0 && (
                    <span className="block text-muted-foreground">
                      {nom?.conditiiMunca.find((x) => x.cod === i.conditiiMunca)?.denumire ?? `Condiții de muncă, codul ${i.conditiiMunca}`}
                    </span>
                  )}
                </TableCell>
                <TableCell>{denumire(nom?.regimuriLucru, i.regimLucruId) || `${i.orePeZi} ore pe zi`}</TableCell>
                <TableCell>{denumire(nom?.gradatii, i.gradatieId)}</TableCell>
                <TableCell>{i.categorieOug63 ? numeCategorieOug63[i.categorieOug63] : 'După funcție'}</TableCell>
                <TableCell className="cifre text-right">
                  {i.salariuMartie2018 ? `${formatLei(i.salariuMartie2018)} lei` : <span className="text-muted-foreground">necompletat</span>}
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Panou>
      <Panou titlu="Salariul de încadrare">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>De la</TableHead>
              <TableHead>Până la</TableHead>
              <TableHead className="text-right">Salariu</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {[...f.salarii].reverse().map((s) => (
              <TableRow key={s.id}>
                <TableCell className="cifre">{formatData(s.deLa) || 'de la angajare'}</TableCell>
                <TableCell className="cifre">{formatData(s.panaLa) || 'în prezent'}</TableCell>
                <TableCell className="cifre text-right">{formatLei(s.valoare)} lei</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Panou>
    </div>
  )
}

function Pagina({ children }: { children: ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <Link to="/angajati" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground">
        <ArrowLeft className="size-4" />
        Angajați
      </Link>
      {children}
    </div>
  )
}

function Panou({ titlu, actiune, children }: { titlu?: string; actiune?: ReactNode; children: ReactNode }) {
  return (
    <section className="rounded-lg border bg-card p-5">
      {(titlu || actiune) && (
        <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
          {titlu && <h2 className="text-base">{titlu}</h2>}
          {actiune && <div className="ml-auto">{actiune}</div>}
        </div>
      )}
      {children}
    </section>
  )
}

function Campuri({ children }: { children: ReactNode }) {
  return <dl className="grid gap-x-8 gap-y-4 sm:grid-cols-2 lg:grid-cols-4">{children}</dl>
}

function Camp({ eticheta, lat, children }: { eticheta: string; lat?: boolean; children: ReactNode }) {
  return (
    <div className={lat ? 'sm:col-span-2' : undefined}>
      <dt className="text-sm text-muted-foreground">{eticheta}</dt>
      <dd className="mt-0.5">{children || <span className="text-muted-foreground">nespecificat</span>}</dd>
    </div>
  )
}
