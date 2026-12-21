import { Banknote, BookOpenCheck, GitCompareArrows, CalendarCheck, CalendarDays, CalendarOff, Calculator, History, ClipboardList, CreditCard, DatabaseBackup, FileSpreadsheet, FileText, Home, Keyboard, KeyRound, ListTree, LogOut, Scale, Settings, ShieldCheck, SlidersHorizontal, UserCog, Users } from 'lucide-react'
import { type ComponentType, useCallback, useState } from 'react'
import { Navigate, NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { Ajutor } from '@/components/Ajutor'
import { Button } from '@/components/ui/button'
import { useLuna } from '@/lib/angajati'
import { usePrimaLuna } from '@/lib/comparare'
import { numeLuna } from '@/lib/format'
import { GardaNesalvate } from '@/components/GardaNesalvate'
import { NumeRol, poateScrie, Roluri, useEu, useIesire } from '@/lib/sesiune'
import { useTastaturaGlobala } from '@/lib/tastatura'
import { cn } from '@/lib/utils'

interface Legatura {
  la: string
  text: string
  icon: ComponentType<{ className?: string }>
}

// Ordinea din meniu urmează luna de lucru: angajații, datele lunii, calculul, statul, plata, închiderea, declarațiile.
const meniuSpital: Legatura[] = [
  { la: '/', text: 'Pagina de start', icon: Home },
  { la: '/angajati', text: 'Angajați', icon: Users },
  { la: '/luna', text: 'Luna de lucru', icon: CalendarDays },
  { la: '/calcul', text: 'Calculul lunii', icon: Calculator },
  { la: '/stat-de-plata', text: 'Stat de plată', icon: Banknote },
  { la: '/recapitulatie', text: 'Recapitulație', icon: ClipboardList },
  { la: '/nota-contabila', text: 'Notă contabilă', icon: BookOpenCheck },
  { la: '/liste', text: 'Liste lunare', icon: FileSpreadsheet },
  { la: '/plata-card', text: 'Plata pe card', icon: CreditCard },
  { la: '/inchidere', text: 'Închiderea lunii', icon: CalendarCheck },
  { la: '/declaratii/d112', text: 'Declarația D112', icon: FileText },
  { la: '/declaratii/d100', text: 'Declarația D100', icon: FileText },
  { la: '/nomenclatoare', text: 'Nomenclatoare', icon: ListTree },
  { la: '/zile-libere', text: 'Zile libere', icon: CalendarOff },
  { la: '/setari', text: 'Setări', icon: SlidersHorizontal },
]
// Pentru cine modifică datele (administratorul spitalului și salarizarea).
const meniuScriere: Legatura[] = [{ la: '/jurnal', text: 'Jurnalul modificărilor', icon: History }]
// Doar pentru administratorul spitalului.
const meniuAdministratorSpital: Legatura[] = [
  { la: '/utilizatori', text: 'Utilizatori', icon: UserCog },
  { la: '/jurnal-acces', text: 'Jurnalul accesului', icon: ShieldCheck },
]
const meniuAdministrare: Legatura[] = [
  { la: '/administrare', text: 'Spitale', icon: Settings },
  { la: '/administrare/parametri', text: 'Parametri legali', icon: Scale },
  { la: '/administrare/migrare-postgres', text: 'Migrare Postgre', icon: DatabaseBackup },
]
// Doar în prima lună în program (până la prima închidere), după calculul lunii.
const comparare: Legatura = { la: '/comparare', text: 'Comparare cu plata de dinainte', icon: GitCompareArrows }

/**
 * Cadrul ecranelor după logare: meniul din stânga și ecranul ales. Fără cont, duce la logare; cu parola provizorie,
 * doar la schimbarea parolei.
 */
export function Cadru() {
  const eu = useEu()
  const iesire = useIesire()
  const navigheaza = useNavigate()
  const locatie = useLocation()
  const deSpital = !!eu.data?.spital && !eu.data.accesProvizoriu
  const primaLuna = usePrimaLuna(deSpital)
  const [ajutor, setAjutor] = useState(false)
  const deschideAjutor = useCallback(() => setAjutor(true), [])
  const mergiLa = useCallback((la: string) => navigheaza(la), [navigheaza])
  useTastaturaGlobala(mergiLa, deschideAjutor)

  if (eu.isPending) return null
  if (!eu.data) return <Navigate to="/logare" replace state={{ de: locatie.pathname }} />

  const u = eu.data
  if (u.accesProvizoriu && locatie.pathname !== '/parola') return <Navigate to="/parola" replace />
  const spital = primaLuna ? meniuSpital.flatMap((l) => (l.la === '/calcul' ? [l, comparare] : [l])) : meniuSpital
  const meniu = u.accesProvizoriu
    ? []
    : u.roluri.includes(Roluri.SuperAdmin)
      ? meniuAdministrare
      : [...spital, ...(poateScrie(u) ? meniuScriere : []), ...(u.roluri.includes(Roluri.AdministratorSpital) ? meniuAdministratorSpital : [])]
  return (
    <div className="flex min-h-svh">
      {/* Meniul rămâne pe loc când ecranul se derulează (tabelele lungi). */}
      <aside className="sticky top-0 flex h-svh w-60 shrink-0 flex-col overflow-y-auto border-r border-sidebar-border bg-sidebar text-sidebar-foreground">
        <div className="border-b border-sidebar-border px-4 py-4">
          <div className="font-heading text-lg font-semibold">Salarii</div>
          <div className="truncate text-sm text-sidebar-muted">{u.spital?.nume ?? 'Administrare generală'}</div>
        </div>
        <nav className="flex-1 space-y-0.5 p-2">
          {meniu.map((l) => {
            // „Spitale” rămâne ales și în fișa unui spital, dar nu în celelalte ecrane de administrare din meniu.
            const altul = meniu.some((m) => m.la !== l.la && m.la.startsWith(l.la + '/') && locatie.pathname.startsWith(m.la))
            return (
            <NavLink
              key={l.la}
              to={l.la}
              end={l.la === '/'}
              aria-current={altul ? 'false' : 'page'}
              className={({ isActive }) =>
                cn(
                  'flex items-center gap-2 rounded-md px-3 py-2 text-sm transition-colors hover:bg-sidebar-accent focus-visible:outline-2 focus-visible:outline-sidebar-ring',
                  isActive && !altul && 'bg-sidebar-accent font-medium text-sidebar-accent-foreground shadow-[inset_3px_0_0_var(--sidebar-primary)]',
                )
              }
            >
              <l.icon className="size-4" />
              {l.text}
            </NavLink>
            )
          })}
        </nav>
        <div className="space-y-2 border-t border-sidebar-border p-3 text-sm">
          <div>
            <div className="truncate font-medium">{u.numeComplet ?? u.email}</div>
            <div className="text-sidebar-muted">{u.roluri.map((r) => NumeRol[r] ?? r).join(', ')}</div>
          </div>
          {!u.accesProvizoriu && (
            <NavLink
              to="/parola"
              className={({ isActive }) =>
                cn(
                  'flex items-center gap-2 rounded-md px-2 py-1.5 text-sm transition-colors hover:bg-sidebar-accent focus-visible:outline-2 focus-visible:outline-sidebar-ring',
                  isActive && 'bg-sidebar-accent font-medium text-sidebar-accent-foreground',
                )
              }
            >
              <KeyRound className="size-4" />
              Parola mea
            </NavLink>
          )}
          <Button
            variant="outline"
            className="w-full border-sidebar-border bg-transparent text-sidebar-foreground hover:bg-sidebar-accent hover:text-sidebar-accent-foreground"
            disabled={iesire.isPending}
            onClick={() => iesire.mutate(undefined, { onSettled: () => navigheaza('/logare') })}
          >
            <LogOut />
            Ieșire din cont
          </Button>
        </div>
      </aside>
      <div className="flex min-w-0 flex-1 flex-col">
        {deSpital ? <BaraLunii ajutor={deschideAjutor} /> : <BaraSimpla ajutor={deschideAjutor} />}
        <main className="min-w-0 flex-1 p-6">
          <Outlet />
          <GardaNesalvate />
        </main>
      </div>
      <Ajutor deschis={ajutor} schimba={setAjutor} />
    </div>
  )
}

/** Bara de sus: luna de lucru a spitalului, mereu la vedere, pe orice ecran. */
function BaraLunii({ ajutor }: { ajutor: () => void }) {
  const luna = useLuna()
  const s = luna.data
  return (
    <div className="sticky top-0 z-20 flex h-11 items-center gap-3 border-b bg-card px-6 text-sm">
      <span className="text-muted-foreground">Luna de lucru</span>
      {s ? (
        <>
          <span className="font-medium first-letter:uppercase">{numeLuna(s.lunaDeLucru)}</span>
          <span
            className={cn(
              'rounded-md px-2 py-0.5 text-xs font-medium',
              s.pornita ? 'bg-accent text-accent-foreground' : 'bg-muted text-muted-foreground',
            )}
          >
            {s.pornita ? 'deschisă' : 'nepornită'}
          </span>
        </>
      ) : (
        <span className="text-muted-foreground">…</span>
      )}
      <ButonAjutor ajutor={ajutor} />
    </div>
  )
}

function BaraSimpla({ ajutor }: { ajutor: () => void }) {
  return (
    <div className="sticky top-0 z-20 flex h-11 items-center border-b bg-card px-6 text-sm">
      <ButonAjutor ajutor={ajutor} />
    </div>
  )
}

function ButonAjutor({ ajutor }: { ajutor: () => void }) {
  return (
    <Button variant="ghost" size="sm" className="ml-auto text-muted-foreground" onClick={ajutor} title="Scurtăturile de tastatură (F1)">
      <Keyboard />
      Scurtături (F1)
    </Button>
  )
}
