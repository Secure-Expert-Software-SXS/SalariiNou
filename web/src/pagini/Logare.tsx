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

/** Ecranul de logare. Stilul final vine din etapa de aspect (Hallmark). */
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
    <main className="flex min-h-svh items-center justify-center bg-muted/40 p-6">
      <div className="w-full max-w-sm space-y-6">
        <div className="space-y-1 text-center">
          <h1 className="text-2xl font-semibold">Salarii</h1>
          <p className="text-sm text-muted-foreground">Intrați în cont cu adresa de e-mail și parola primite.</p>
        </div>
        <form
          className="space-y-4 rounded-xl bg-card p-6 ring-1 ring-foreground/10"
          onSubmit={form.handleSubmit((d) => logare.mutate(d))}
          noValidate
        >
          {logare.error && (
            <Alert variant="destructive">
              <AlertDescription>{logare.error.message}</AlertDescription>
            </Alert>
          )}
          <div className="space-y-2">
            <Label htmlFor="email">E-mail</Label>
            <Input id="email" type="email" autoComplete="username" autoFocus aria-invalid={!!erori.email} {...form.register('email')} />
            {erori.email && <p className="text-sm text-destructive">{erori.email.message}</p>}
          </div>
          <div className="space-y-2">
            <Label htmlFor="parola">Parola</Label>
            <Input id="parola" type="password" autoComplete="current-password" aria-invalid={!!erori.parola} {...form.register('parola')} />
            {erori.parola && <p className="text-sm text-destructive">{erori.parola.message}</p>}
          </div>
          <Button type="submit" className="w-full" size="lg" disabled={logare.isPending}>
            {logare.isPending ? 'Se verifică…' : 'Intră în cont'}
          </Button>
        </form>
      </div>
    </main>
  )
}
