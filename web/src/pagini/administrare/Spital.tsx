import { useMutation, useQueryClient } from '@tanstack/react-query'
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
import { Skeleton } from '@/components/ui/skeleton'
import { cuiFaraRo, esteCuiValid, type StareSpital, textStareSpital, useSpital } from '@/lib/administrare'
import { api } from '@/lib/api'
import { formatData, formatNumar, numeLuna } from '@/lib/format'
import { useTrimitere } from '@/lib/formular'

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
      {s.activ && !s.problemaBaza && !s.configurat && <Neconfigurat s={s} />}

      <dl className="grid max-w-4xl gap-x-8 gap-y-4 sm:grid-cols-4">
        <Cifra eticheta="Starea">{textStareSpital(s)}</Cifra>
        <Cifra eticheta="Angajați">{formatNumar(s.angajati)}</Cifra>
        <Cifra eticheta="Luna de lucru">{s.lunaDeLucru ? numeLuna(s.lunaDeLucru) : 'Nepornită'}</Cifra>
        <Cifra eticheta="Ultima lună închisă">{s.ultimaLunaInchisa ? numeLuna(s.ultimaLunaInchisa) : 'Niciuna'}</Cifra>
      </dl>

      <section aria-labelledby="conturi" className="space-y-3">
        <h2 id="conturi" className="text-xl">Conturile spitalului</h2>
        <p className="max-w-prose text-sm text-muted-foreground">
          De obicei conturile colegilor le face administratorul spitalului. De aici se poate ajuta când el lipsește sau și-a
          uitat parola.
        </p>
        <ConturiSpital adresa={`/api/admin/spitale/${s.cod}/utilizatori`} />
      </section>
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
        <Button variant="outline" size="sm" onClick={() => setModific(true)}>Modifică datele spitalului</Button>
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
    <Alert>
      <AlertTitle>Spitalul nu e încă configurat</AlertTitle>
      <AlertDescription className="space-y-3">
        <p>
          Baza lui e goală și așteaptă datele din programul vechi. Dacă spitalul își introduce angajații direct în program,
          configurați-l din șablonul național (parametrii legali, nomenclatoarele naționale, setările obișnuite).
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
