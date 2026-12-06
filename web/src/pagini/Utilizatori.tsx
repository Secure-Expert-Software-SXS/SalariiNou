import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { toast } from 'sonner'
import { Alegere, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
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
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { api } from '@/lib/api'
import { formatDataOra } from '@/lib/format'
import { useTrimitere } from '@/lib/formular'
import { type Cont, type ContCuParola, RoluriSpital, useConturi } from '@/lib/utilizatori'

const numeRol = (rol: string) => RoluriSpital.find((r) => r.rol === rol)?.nume ?? rol

function textStare(c: Cont) {
  if (c.stare === 'Blocat') return 'Blocat'
  if (c.stare === 'BlocatTemporar') return `Blocat până la ${formatDataOra(c.blocatPanaLa!)} (parolă greșită de prea multe ori)`
  return c.accesProvizoriu ? 'Activ, nu și-a schimbat încă parola provizorie' : 'Activ'
}

/** Ce acțiune cere confirmare: blocarea sau o parolă provizorie nouă. */
type Intrebare = { fel: 'blocare' | 'parola'; cont: Cont } | null

/**
 * Conturile colegilor de la spital (doar pentru administratorul spitalului): cont nou cu parolă provizorie, nume și rol,
 * blocare, parolă nouă pentru cine și-a uitat-o. Conturile nu se șterg: cine pleacă se blochează.
 */
export function Utilizatori() {
  const conturi = useConturi()
  const qc = useQueryClient()
  // null = nimic deschis; „nou” = cont nou; un id = contul care se modifică.
  const [deschis, setDeschis] = useState<string | null>(null)
  const [parola, setParola] = useState<ContCuParola | null>(null)
  const [intrebare, setIntrebare] = useState<Intrebare>(null)

  const actiune = useMutation({
    mutationFn: ({ fel, cont }: { fel: 'blocare' | 'deblocare' | 'parola'; cont: Cont }) =>
      api.post<Cont | ContCuParola>(`/api/spital/utilizatori/${cont.id}/${fel === 'parola' ? 'parola-noua' : fel}`),
    onSuccess: async (r, { fel, cont }) => {
      await qc.invalidateQueries({ queryKey: ['utilizatori'] })
      setIntrebare(null)
      if (fel === 'parola') setParola(r as ContCuParola)
      else toast.success(fel === 'blocare' ? `Contul lui ${cont.numeComplet} a fost blocat.` : `Contul lui ${cont.numeComplet} a fost deblocat.`)
    },
    onError: (e) => {
      setIntrebare(null)
      toast.error(e.message)
    },
  })

  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl">Utilizatori</h1>
        <p className="max-w-prose text-muted-foreground">
          Conturile colegilor de la acest spital. Un cont nu se șterge: când cineva pleacă, contul i se blochează.
        </p>
      </header>

      {parola && <ParolaProvizorie p={parola} gata={() => setParola(null)} />}

      {conturi.error ? (
        <p className="text-destructive">{conturi.error.message}</p>
      ) : !conturi.data ? (
        <Skeleton className="h-64" aria-busy="true" aria-label="Se încarcă" />
      ) : (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Numele</TableHead>
              <TableHead>E-mail</TableHead>
              <TableHead>Rolul</TableHead>
              <TableHead className="whitespace-normal">Starea</TableHead>
              <TableHead><span className="sr-only">Acțiuni</span></TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {conturi.data.map((c) =>
              deschis === c.id ? (
                <TableRow key={c.id} className="hover:bg-transparent">
                  <TableCell colSpan={5} className="whitespace-normal bg-muted/40 py-4">
                    <FormularCont cont={c} gata={() => setDeschis(null)} />
                  </TableCell>
                </TableRow>
              ) : (
                <TableRow key={c.id} className="align-top">
                  <TableCell className="whitespace-normal font-medium">
                    {c.numeComplet}
                    {c.esteEu && <span className="block text-sm font-normal text-muted-foreground">Contul dumneavoastră</span>}
                  </TableCell>
                  <TableCell>{c.email}</TableCell>
                  <TableCell>{numeRol(c.rol)}</TableCell>
                  <TableCell className={c.stare === 'Activ' ? 'whitespace-normal' : 'whitespace-normal text-destructive'}>{textStare(c)}</TableCell>
                  <TableCell className="text-right">
                    {!c.esteEu && (
                      <div className="flex flex-wrap justify-end gap-2">
                        <Button variant="outline" size="sm" disabled={deschis !== null} onClick={() => setDeschis(c.id)}
                          aria-label={`Modifică: ${c.numeComplet}`}>
                          Modifică
                        </Button>
                        <Button variant="outline" size="sm" disabled={deschis !== null || actiune.isPending}
                          onClick={() => setIntrebare({ fel: 'parola', cont: c })} aria-label={`Parolă nouă: ${c.numeComplet}`}>
                          Parolă nouă
                        </Button>
                        {c.stare === 'Activ' ? (
                          <Button variant="outline" size="sm" disabled={deschis !== null || actiune.isPending}
                            onClick={() => setIntrebare({ fel: 'blocare', cont: c })} aria-label={`Blochează: ${c.numeComplet}`}>
                            Blochează
                          </Button>
                        ) : (
                          <Button variant="outline" size="sm" disabled={deschis !== null || actiune.isPending}
                            onClick={() => actiune.mutate({ fel: 'deblocare', cont: c })} aria-label={`Deblochează: ${c.numeComplet}`}>
                            Deblochează
                          </Button>
                        )}
                      </div>
                    )}
                  </TableCell>
                </TableRow>
              ),
            )}
          </TableBody>
        </Table>
      )}

      {deschis === 'nou' ? (
        <section aria-labelledby="cont-nou" className="space-y-3 border-t pt-4">
          <h2 id="cont-nou" className="font-medium">Cont nou</h2>
          <FormularCont gata={(r) => { setDeschis(null); if (r) setParola(r) }} />
        </section>
      ) : (
        <Button variant="outline" className="h-9" disabled={deschis !== null} onClick={() => { setParola(null); setDeschis('nou') }}>
          <Plus />
          Adaugă un cont
        </Button>
      )}

      <AlertDialog open={intrebare !== null} onOpenChange={(d) => !d && !actiune.isPending && setIntrebare(null)}>
        <AlertDialogContent>
          {intrebare && (
            <>
              <AlertDialogHeader>
                <AlertDialogTitle>
                  {intrebare.fel === 'blocare' ? `Blocați contul lui ${intrebare.cont.numeComplet}?` : `Parolă nouă pentru ${intrebare.cont.numeComplet}?`}
                </AlertDialogTitle>
                <AlertDialogDescription>
                  {intrebare.fel === 'blocare'
                    ? 'Nu va mai putea intra în program, iar dacă lucrează acum, iese în câteva minute. Contul se poate debloca oricând.'
                    : 'Parola de acum nu va mai merge. Primiți o parolă provizorie, pe care i-o dați colegului; la intrare își alege una nouă.'}
                </AlertDialogDescription>
              </AlertDialogHeader>
              <AlertDialogFooter>
                <AlertDialogCancel disabled={actiune.isPending}>Renunță</AlertDialogCancel>
                <AlertDialogAction disabled={actiune.isPending} onClick={() => actiune.mutate(intrebare)}>
                  {intrebare.fel === 'blocare' ? 'Blochează contul' : 'Dă parolă nouă'}
                </AlertDialogAction>
              </AlertDialogFooter>
            </>
          )}
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}

/** Parola provizorie, arătată o singură dată, ca administratorul s-o dea colegului. */
function ParolaProvizorie({ p, gata }: { p: ContCuParola; gata: () => void }) {
  return (
    <Alert role="status">
      <AlertTitle>Parola provizorie pentru {p.cont.numeComplet}</AlertTitle>
      <AlertDescription className="space-y-3">
        <p className="cifre font-mono text-xl text-foreground">{p.parolaProvizorie}</p>
        <p>
          Dați-o colegului împreună cu adresa {p.cont.email}. Nu se mai arată după ce închideți acest mesaj. La prima intrare
          își alege o parolă nouă.
        </p>
        <div className="flex gap-2">
          <Button variant="outline" size="sm"
            onClick={() => navigator.clipboard.writeText(p.parolaProvizorie).then(() => toast.success('Parola a fost copiată.'))}>
            Copiază parola
          </Button>
          <Button size="sm" onClick={gata}>Am notat-o</Button>
        </div>
      </AlertDescription>
    </Alert>
  )
}

interface Valori {
  email: string
  numeComplet: string
  rol: string
}

/** Contul nou (e-mail, nume, rol) sau modificarea numelui și rolului unui cont. */
function FormularCont({ cont, gata }: { cont?: Cont; gata: (r?: ContCuParola) => void }) {
  const form = useForm<Valori>({ defaultValues: { email: cont?.email ?? '', numeComplet: cont?.numeComplet ?? '', rol: cont?.rol ?? '' } })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v): Promise<Cont | ContCuParola> =>
      cont
        ? api.put<Cont>(`/api/spital/utilizatori/${cont.id}`, { numeComplet: v.numeComplet, rol: v.rol })
        : api.post<ContCuParola>('/api/spital/utilizatori', v),
    {
      deReincarcat: [['utilizatori']],
      confirmare: cont ? 'Contul a fost modificat.' : 'Contul a fost creat.',
      dupa: (r) => gata('parolaProvizorie' in r ? r : undefined),
    },
  )
  const e = form.formState.errors
  const rol = useWatch({ control: form.control, name: 'rol' })

  return (
    <form className="space-y-4" onSubmit={trimite} noValidate aria-label={cont ? `Modifică: ${cont.numeComplet}` : 'Cont nou'}>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        {!cont && (
          <Camp id="email" eticheta="E-mail" eroare={e.email?.message} explicatie="Cu el intră în program." lat>
            <Input id="email" type="email" className="h-9" autoComplete="off" autoFocus aria-invalid={!!e.email}
              {...form.register('email', { required: 'Scrieți adresa de e-mail a colegului.' })} />
          </Camp>
        )}
        <Camp id="numeComplet" eticheta="Numele și prenumele" eroare={e.numeComplet?.message} lat>
          <Input id="numeComplet" className="h-9" autoFocus={!!cont} aria-invalid={!!e.numeComplet}
            {...form.register('numeComplet', { validate: (v) => v.trim() !== '' || 'Scrieți numele și prenumele colegului.' })} />
        </Camp>
        <Camp id="rol" eticheta="Rolul" eroare={e.rol?.message} explicatie={RoluriSpital.find((r) => r.rol === rol)?.descriere} lat>
          <Alegere id="rol" aria-invalid={!!e.rol} {...form.register('rol', { required: 'Alegeți rolul.' })}>
            <option value="">Alegeți rolul</option>
            {RoluriSpital.map((r) => <option key={r.rol} value={r.rol}>{r.nume}</option>)}
          </Alegere>
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={() => gata()} text={cont ? 'Salvează' : 'Creează contul'} />
    </form>
  )
}
