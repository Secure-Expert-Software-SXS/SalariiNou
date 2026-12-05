import { Banknote, CalendarCheck, CalendarDays, Calculator, Home, LogOut, Settings, Users } from 'lucide-react'
import type { ComponentType } from 'react'
import { Navigate, NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { NumeRol, Roluri, useEu, useIesire } from '@/lib/sesiune'
import { cn } from '@/lib/utils'

interface Legatura {
  la: string
  text: string
  icon: ComponentType<{ className?: string }>
}

// Ordinea din meniu urmează luna de lucru: angajații, datele lunii, calculul, statul, închiderea.
const meniuSpital: Legatura[] = [
  { la: '/', text: 'Pagina de start', icon: Home },
  { la: '/angajati', text: 'Angajați', icon: Users },
  { la: '/luna', text: 'Luna de lucru', icon: CalendarDays },
  { la: '/calcul', text: 'Calculul lunii', icon: Calculator },
  { la: '/stat-de-plata', text: 'Stat de plată', icon: Banknote },
  { la: '/inchidere', text: 'Închiderea lunii', icon: CalendarCheck },
]
const meniuAdministrare: Legatura[] = [{ la: '/administrare', text: 'Spitale', icon: Settings }]

/** Cadrul ecranelor după logare: meniul din stânga și ecranul ales. Fără cont, duce la logare. */
export function Cadru() {
  const eu = useEu()
  const iesire = useIesire()
  const navigheaza = useNavigate()
  const locatie = useLocation()

  if (eu.isPending) return null
  if (!eu.data) return <Navigate to="/logare" replace state={{ de: locatie.pathname }} />

  const u = eu.data
  const meniu = u.roluri.includes(Roluri.SuperAdmin) ? meniuAdministrare : meniuSpital
  return (
    <div className="flex min-h-svh">
      <aside className="flex w-60 shrink-0 flex-col border-r bg-sidebar text-sidebar-foreground">
        <div className="border-b px-4 py-3">
          <div className="font-semibold">Salarii</div>
          <div className="truncate text-sm text-muted-foreground">{u.spital?.nume ?? 'Administrare generală'}</div>
        </div>
        <nav className="flex-1 space-y-0.5 p-2">
          {meniu.map((l) => (
            <NavLink
              key={l.la}
              to={l.la}
              end={l.la === '/'}
              className={({ isActive }) =>
                cn(
                  'flex items-center gap-2 rounded-md px-3 py-2 text-sm hover:bg-sidebar-accent',
                  isActive && 'bg-sidebar-accent font-medium text-sidebar-accent-foreground',
                )
              }
            >
              <l.icon className="size-4" />
              {l.text}
            </NavLink>
          ))}
        </nav>
        <div className="space-y-2 border-t p-3 text-sm">
          <div>
            <div className="truncate font-medium">{u.numeComplet ?? u.email}</div>
            <div className="text-muted-foreground">{u.roluri.map((r) => NumeRol[r] ?? r).join(', ')}</div>
          </div>
          <Button
            variant="outline"
            className="w-full"
            disabled={iesire.isPending}
            onClick={() => iesire.mutate(undefined, { onSettled: () => navigheaza('/logare') })}
          >
            <LogOut />
            Ieșire din cont
          </Button>
        </div>
      </aside>
      <main className="min-w-0 flex-1 p-6">
        <Outlet />
      </main>
    </div>
  )
}
