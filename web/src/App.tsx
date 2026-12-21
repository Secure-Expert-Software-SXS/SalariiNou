import { MutationCache, QueryCache, QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { createBrowserRouter, RouterProvider } from 'react-router'
import { Toaster } from '@/components/ui/sonner'
import { Cadru } from '@/components/Cadru'
import { EroareApi } from '@/lib/api'
import { Angajati } from '@/pagini/Angajati'
import { FisaAngajat } from '@/pagini/FisaAngajat'
import { Angajare } from '@/pagini/Angajare'
import { Calcul } from '@/pagini/Calcul'
import { D100 } from '@/pagini/D100'
import { D112 } from '@/pagini/D112'
import { Inchidere } from '@/pagini/Inchidere'
import { InLucru } from '@/pagini/InLucru'
import { Logare } from '@/pagini/Logare'
import { Luna } from '@/pagini/Luna'
import { Nomenclatoare } from '@/pagini/Nomenclatoare'
import { ParolaMea } from '@/pagini/ParolaMea'
import { PlataCard } from '@/pagini/PlataCard'
import { Comparare } from '@/pagini/Comparare'
import { NotaContabila } from '@/pagini/NotaContabila'
import { Liste } from '@/pagini/Liste'
import { Recapitulatie } from '@/pagini/Recapitulatie'
import { Setari } from '@/pagini/Setari'
import { ZileLibere } from './pagini/ZileLibere'
import { Incadrare } from './pagini/Incadrare'
import { Indexare } from './pagini/Indexare'
import { Jurnal } from './pagini/Jurnal'
import { JurnalAcces } from './pagini/JurnalAcces'
import { Start } from '@/pagini/Start'
import { StatPlata } from '@/pagini/StatPlata'
import { Utilizatori } from '@/pagini/Utilizatori'
import { MigrarePostgres } from '@/pagini/administrare/MigrarePostgres'
import { Parametri } from '@/pagini/administrare/Parametri'
import { Spital } from '@/pagini/administrare/Spital'
import { Spitale } from '@/pagini/administrare/Spitale'
import { SpitalNou } from '@/pagini/administrare/SpitalNou'

// Sesiunea expirată (401) la orice cerere: se reîncarcă contul, iar cadrul duce la logare.
function laEroare(e: Error) {
  if (e instanceof EroareApi && e.status === 401) {
    void clientDate.invalidateQueries({ queryKey: ['eu'] })
  }
}
const clientDate = new QueryClient({
  queryCache: new QueryCache({ onError: laEroare }),
  mutationCache: new MutationCache({ onError: laEroare }),
  defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
})

const rute = createBrowserRouter([
  { path: '/logare', element: <Logare /> },
  {
    element: <Cadru />,
    children: [
      { index: true, element: <Start /> },
      { path: 'angajati', element: <Angajati /> },
      { path: 'angajati/nou', element: <Angajare /> },
      { path: 'angajati/indexare', element: <Indexare /> },
      { path: 'angajati/incadrare', element: <Incadrare /> },
      { path: 'angajati/:marca', element: <FisaAngajat /> },
      { path: 'luna', element: <Luna /> },
      { path: 'calcul', element: <Calcul /> },
      { path: 'comparare', element: <Comparare /> },
      { path: 'stat-de-plata', element: <StatPlata /> },
      { path: 'recapitulatie', element: <Recapitulatie /> },
      { path: 'liste', element: <Liste /> },
      { path: 'nota-contabila', element: <NotaContabila /> },
      { path: 'plata-card', element: <PlataCard /> },
      { path: 'inchidere', element: <Inchidere /> },
      { path: 'declaratii/d112', element: <D112 /> },
      { path: 'declaratii/d100', element: <D100 /> },
      { path: 'nomenclatoare', element: <Nomenclatoare /> },
      { path: 'setari', element: <Setari /> },
      { path: 'zile-libere', element: <ZileLibere /> },
      { path: 'jurnal', element: <Jurnal /> },
      { path: 'jurnal-acces', element: <JurnalAcces /> },
      { path: 'utilizatori', element: <Utilizatori /> },
      { path: 'parola', element: <ParolaMea /> },
      { path: 'administrare', element: <Spitale /> },
      { path: 'administrare/spital-nou', element: <SpitalNou /> },
      { path: 'administrare/parametri', element: <Parametri /> },
      { path: 'administrare/migrare-postgres', element: <MigrarePostgres /> },
      { path: 'administrare/spitale/:cod', element: <Spital /> },
      { path: '*', element: <InLucru titlu="Pagina nu există" /> },
    ],
  },
], { basename: import.meta.env.BASE_URL.replace(/\/$/, '') || '/' })

export default function App() {
  return (
    <QueryClientProvider client={clientDate}>
      <RouterProvider router={rute} />
      <Toaster theme="light" position="bottom-right" />
    </QueryClientProvider>
  )
}
