import { useQuery } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { Link, Navigate } from 'react-router'
import { AvertismentCertificat, AvertismentCopiiSpital } from '@/components/StareCopii'
import { Button, buttonVariants } from '@/components/ui/button'
import { api, EroareApi } from '@/lib/api'
import { type StatDePlata, type VerificareInchidere, schimbatDupaCalcul, useStatDePlata, useVerificareInchidere } from '@/lib/calcul'
import { formatDataOra, formatLei, numeLuna } from '@/lib/format'
import { Roluri, useEu } from '@/lib/sesiune'
import { cn } from '@/lib/utils'

interface Rezumat {
  spital: { cod: string; nume: string }
  persoane: number
  contracte: number
  /** Nicio lună închisă în programul nou: se compară cu plata de dinainte. */
  primaLuna: boolean
}

interface StareLuni {
  lunaDeLucru: string
  pornita: boolean
  ultimaLunaInchisa: string | null
}

type StarePas = 'gata' | 'acum' | 'urmeaza'

interface Pas {
  titlu: string
  stare: StarePas
  detaliu: string
  la: string
  actiune: string
}

/** Cei patru pași ai lunii de lucru, cu starea fiecăruia, din calcul și din verificarea de închidere. */
function pasii(stat: StatDePlata, inchidere: VerificareInchidere | undefined): Pas[] {
  const calculata = stat.dataCalcul !== null
  const deRecalculat = !!schimbatDupaCalcul(inchidere)
  const angajati = stat.grupe.reduce((n, g) => n + g.randuri.length, 0)
  const deRezolvat = inchidere?.probleme.length ?? 0
  return [
    {
      titlu: 'Datele lunii',
      stare: calculata && !deRecalculat ? 'gata' : 'acum',
      detaliu: 'Pontaj, concedii, gărzi, prime și rețineri.',
      la: '/luna',
      actiune: 'Deschide luna',
    },
    {
      titlu: 'Calculul',
      stare: !calculata || deRecalculat ? (calculata ? 'acum' : 'urmeaza') : 'gata',
      detaliu: !calculata
        ? 'Luna nu a fost calculată încă.'
        : deRecalculat
          ? 'Datele s-au schimbat după calcul: calculați din nou.'
          : `Calculată pe ${formatDataOra(stat.dataCalcul!)}.`,
      la: '/calcul',
      actiune: calculata ? 'Calculează din nou' : 'Calculează luna',
    },
    {
      titlu: 'Statul de plată',
      stare: calculata ? 'gata' : 'urmeaza',
      detaliu: calculata ? `${angajati} angajați, ${formatLei(stat.total.dePlata)} lei de plată.` : 'Apare după calcul.',
      la: '/stat-de-plata',
      actiune: 'Vezi statul',
    },
    {
      titlu: 'Închiderea lunii',
      stare: calculata && !deRecalculat ? 'acum' : 'urmeaza',
      detaliu: !inchidere
        ? 'Se verifică…'
        : inchidere.sePoateInchide
          ? 'Luna se poate închide.'
          : deRezolvat === 1
            ? 'O problemă de rezolvat înainte.'
            : `${deRezolvat} probleme de rezolvat înainte.`,
      la: '/inchidere',
      actiune: 'Verifică închiderea',
    },
  ]
}

const textStare: Record<StarePas, string> = { gata: 'Făcut', acum: 'De făcut acum', urmeaza: 'Urmează' }

/** Pagina de start: a spitalului sau, pentru super-admin, lista spitalelor. */
export function Start() {
  const eu = useEu()
  if (eu.data?.roluri.includes(Roluri.SuperAdmin)) return <Navigate to="/administrare" replace />
  return <StartSpital />
}

/** Pagina de start a unui spital: luna de lucru și cei patru pași ai ei. */
function StartSpital() {
  const eu = useEu()
  const administrator = eu.data?.roluri.includes(Roluri.AdministratorSpital) === true
  const rezumat = useQuery({ queryKey: ['rezumat'], queryFn: () => api.get<Rezumat>('/api/spital/rezumat') })
  const luna = useQuery({ queryKey: ['luna'], queryFn: () => api.get<StareLuni>('/api/spital/luna') })
  const pornita = luna.data?.pornita === true
  const stat = useStatDePlata(pornita ? luna.data?.lunaDeLucru : undefined)
  const inchidere = useVerificareInchidere(pornita)

  const eroare = [rezumat, luna, stat].find((q) => q.isError)?.error
  if (eroare) {
    return (
      <Ecran titlu="Pagina de start">
        <p className="text-destructive">{eroare instanceof EroareApi ? eroare.message : 'Datele nu s-au putut încărca.'}</p>
        <Button variant="outline" className="mt-4" onClick={() => window.location.reload()}>Încearcă din nou</Button>
      </Ecran>
    )
  }
  if (!rezumat.data || !luna.data || (pornita && !stat.data)) {
    return <Schelet />
  }

  const r = rezumat.data
  if (!pornita) {
    return (
      <Ecran spital={r.spital.nume} titlu={numeLuna(luna.data.lunaDeLucru)}>
        {administrator && <AvertismentCopiiSpital />}
        {administrator && <AvertismentCertificat adresa="/api/spital/certificat" indemn="Anunțați persoana care se ocupă de serverul programului." />}
        <div className="max-w-xl space-y-3 rounded-lg border bg-card p-6">
          <h2 className="text-lg">Luna nu e pornită</h2>
          <p className="text-muted-foreground">
            {r.contracte === 0
              ? 'Spitalul nu are încă angajați. Porniți luna de lucru, apoi adăugați angajații.'
              : 'Porniți luna de lucru ca să introduceți pontajul și să calculați salariile.'}
          </p>
          <Link to="/luna" className={buttonVariants()}>Pornește luna</Link>
        </div>
      </Ecran>
    )
  }

  const s = stat.data!
  const lista = pasii(s, inchidere.data)
  return (
    <Ecran spital={r.spital.nume} titlu={numeLuna(luna.data.lunaDeLucru)} subtitlu="Luna de lucru">
      {administrator && <AvertismentCopiiSpital />}
        {administrator && <AvertismentCertificat adresa="/api/spital/certificat" indemn="Anunțați persoana care se ocupă de serverul programului." />}
      <ol className="grid max-w-5xl gap-px overflow-hidden rounded-lg border bg-border md:grid-cols-4">
        {lista.map((p, i) => (
          <li key={p.titlu} className={cn('flex flex-col gap-3 bg-card p-5', p.stare === 'acum' && 'bg-accent')}>
            <div className="flex items-baseline gap-2">
              <span className="cifre font-heading text-2xl text-muted-foreground">{i + 1}</span>
              <h2 className="text-base">{p.titlu}</h2>
            </div>
            <p className={cn('text-sm font-medium', p.stare === 'acum' ? 'text-primary' : 'text-muted-foreground')}>
              {textStare[p.stare]}
            </p>
            <p className="cifre flex-1 text-sm">{p.detaliu}</p>
            <Link to={p.la} className={cn(buttonVariants({ variant: p.stare === 'acum' ? 'default' : 'outline' }), 'self-start')}>
              {p.actiune}
            </Link>
          </li>
        ))}
      </ol>

      {r.primaLuna && s.dataCalcul && (
        <p className="max-w-5xl text-sm">
          Prima lună în program: comparați calculul cu ce ați plătit înainte, angajat cu angajat.{' '}
          <Link to="/comparare" className="font-medium text-primary underline-offset-4 hover:underline">Comparare cu plata de dinainte</Link>
        </p>
      )}

      {s.dataCalcul && (
        <dl className="grid max-w-5xl gap-6 sm:grid-cols-3">
          <Cifra eticheta="Venit brut, total" valoare={`${formatLei(s.total.venitBrut)} lei`} />
          <Cifra eticheta="De plată, total" valoare={`${formatLei(s.total.dePlata)} lei`} />
          <Cifra eticheta="Contracte în spital" valoare={String(r.contracte)} />
        </dl>
      )}
    </Ecran>
  )
}

function Ecran({ spital, titlu, subtitlu, children }: { spital?: string; titlu: string; subtitlu?: string; children: ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-8">
      <header className="space-y-1">
        {spital && <p className="text-sm text-muted-foreground">{spital}</p>}
        <h1 className="text-3xl first-letter:uppercase">{titlu}</h1>
        {subtitlu && <p className="text-muted-foreground">{subtitlu}</p>}
      </header>
      {children}
    </div>
  )
}

function Cifra({ eticheta, valoare }: { eticheta: string; valoare: string }) {
  return (
    <div className="space-y-1 border-t pt-3">
      <dt className="text-sm text-muted-foreground">{eticheta}</dt>
      <dd className="font-heading text-2xl">{valoare}</dd>
    </div>
  )
}

/** Locul paginii, cât se încarcă datele: aceeași formă, fără conținut. */
function Schelet() {
  return (
    <div className="mx-auto max-w-6xl animate-pulse space-y-8" aria-busy="true" aria-label="Se încarcă">
      <div className="space-y-2">
        <div className="h-4 w-40 rounded bg-muted" />
        <div className="h-8 w-64 rounded bg-muted" />
      </div>
      <div className="grid max-w-5xl gap-px rounded-lg border md:grid-cols-4">
        {[0, 1, 2, 3].map((i) => <div key={i} className="h-44 bg-muted/60" />)}
      </div>
    </div>
  )
}
