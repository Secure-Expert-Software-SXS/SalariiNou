import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation } from 'react-router'
import { z } from 'zod'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useEu, useLogare } from '@/lib/sesiune'

const schema = z.object({
  email: z.string().trim().min(1, 'Scrieți adresa de e-mail.').email('Adresa de e-mail nu e scrisă corect.'),
  parola: z.string().min(1, 'Scrieți parola.'),
})
type DateLogare = z.infer<typeof schema>

/** Ecranul de logare: numele aplicației și ce face, lângă formular. */
export function Logare() {
  const eu = useEu()
  const logare = useLogare()
  const locatie = useLocation()
  const form = useForm<DateLogare>({ resolver: zodResolver(schema), defaultValues: { email: '', parola: '' } })

  if (eu.data) {
    const inapoi = (locatie.state as { de?: string } | null)?.de ?? '/'
    return <Navigate to={inapoi} replace />
  }

  const erori = form.formState.errors
  return (
    <main className="grid min-h-svh lg:grid-cols-[minmax(0,5fr)_minmax(0,7fr)]">
      <section className="flex flex-col justify-between gap-10 bg-panou-logare px-6 py-4 text-panou-logare-text lg:p-12">
        <div className="font-heading text-xl font-semibold">
          Salarii
        </div>
        <div className="hidden max-w-md space-y-4 lg:block">
          <h1 className="text-4xl leading-[1.05] lg:text-5xl">De la pontaj la statul de plată.</h1>
          <p className="text-lg text-panou-logare-slab">Salarizarea spitalului, lună de lună, în același loc.</p>
        </div>
        <p className="hidden text-sm text-panou-logare-slab lg:block">Pentru salarizare și contabilitate.</p>
      </section>
      <section className="flex items-center justify-center p-6 lg:p-12">
        <form className="w-full max-w-sm space-y-5" onSubmit={form.handleSubmit((d) => logare.mutate(d))} noValidate>
          <div className="space-y-1">
            <h2 className="text-2xl">Intrați în cont</h2>
            <p className="text-sm text-muted-foreground">Cu adresa de e-mail și parola primite de la administrator.</p>
          </div>
          {import.meta.env.VITE_PREVIZUALIZARE && (
            <Alert>
              <AlertDescription>
                Aceasta este doar o previzualizare a ecranelor, publicată pe GitHub. Programul are nevoie de serverul lui
                (instalat la spital sau în cloud), deci aici nu se poate intra în cont.
              </AlertDescription>
            </Alert>
          )}
          {logare.error && (
            <Alert variant="destructive">
              <AlertDescription>{logare.error.message}</AlertDescription>
            </Alert>
          )}
          <div className="space-y-2">
            <Label htmlFor="email">E-mail</Label>
            <Input id="email" type="email" autoComplete="username" autoFocus className="h-10" aria-invalid={!!erori.email} {...form.register('email')} />
            {erori.email && <p className="text-sm text-destructive">{erori.email.message}</p>}
          </div>
          <div className="space-y-2">
            <Label htmlFor="parola">Parola</Label>
            <Input id="parola" type="password" autoComplete="current-password" className="h-10" aria-invalid={!!erori.parola} {...form.register('parola')} />
            {erori.parola && <p className="text-sm text-destructive">{erori.parola.message}</p>}
          </div>
          <Button type="submit" className="h-10 w-full" disabled={logare.isPending}>
            {logare.isPending ? 'Se verifică…' : 'Intră în cont'}
          </Button>
        </form>
      </section>
    </main>
  )
}
