import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router'
import { ButoaneFormular, Camp, ProblemeFormular } from '@/components/formular'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Input } from '@/components/ui/input'
import { api } from '@/lib/api'
import { useTrimitere } from '@/lib/formular'
import { useEu } from '@/lib/sesiune'

interface Valori {
  parolaVeche: string
  parolaNoua: string
  repetare: string
}

/**
 * Schimbarea propriei parole. Cu parola provizorie dată de administrator (cont nou sau parolă uitată), acesta e singurul
 * ecran deschis până la alegerea unei parole noi.
 */
export function ParolaMea() {
  const eu = useEu().data
  const provizorie = !!eu?.accesProvizoriu
  const navigheaza = useNavigate()
  const form = useForm<Valori>({ defaultValues: { parolaVeche: '', parolaNoua: '', repetare: '' } })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) => api.post('/api/autentificare/parola', { parolaVeche: v.parolaVeche, parolaNoua: v.parolaNoua }),
    {
      deReincarcat: [['eu']],
      confirmare: 'Parola a fost schimbată.',
      dupa: () => (provizorie ? navigheaza('/', { replace: true }) : form.reset()),
    },
  )
  const e = form.formState.errors

  return (
    <div className="mx-auto max-w-xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl">Parola mea</h1>
        <p className="text-muted-foreground">{eu?.email}</p>
      </header>
      {provizorie && (
        <Alert>
          <AlertDescription>
            Ați intrat cu o parolă provizorie, primită de la administratorul spitalului. Alegeți-vă acum o parolă nouă, pe care
            o știți doar dumneavoastră; după aceea puteți lucra în program.
          </AlertDescription>
        </Alert>
      )}
      <form className="space-y-4 rounded-lg border bg-card p-6" onSubmit={trimite} noValidate>
        <ProblemeFormular probleme={probleme} />
        <Camp id="parolaVeche" eticheta={provizorie ? 'Parola provizorie' : 'Parola de acum'} eroare={e.parolaVeche?.message}>
          <Input id="parolaVeche" type="password" className="h-9" autoComplete="current-password" autoFocus aria-invalid={!!e.parolaVeche}
            {...form.register('parolaVeche', { required: provizorie ? 'Scrieți parola provizorie.' : 'Scrieți parola de acum.' })} />
        </Camp>
        <Camp id="parolaNoua" eticheta="Parola nouă" eroare={e.parolaNoua?.message}
          explicatie="Cel puțin 12 caractere. O propoziție scurtă, pe care o țineți minte ușor, e o parolă bună.">
          <Input id="parolaNoua" type="password" className="h-9" autoComplete="new-password" aria-invalid={!!e.parolaNoua}
            {...form.register('parolaNoua', {
              required: 'Scrieți parola nouă.',
              minLength: { value: 12, message: 'Parola nouă trebuie să aibă cel puțin 12 caractere.' },
            })} />
        </Camp>
        <Camp id="repetare" eticheta="Parola nouă, încă o dată" eroare={e.repetare?.message}>
          <Input id="repetare" type="password" className="h-9" autoComplete="new-password" aria-invalid={!!e.repetare}
            {...form.register('repetare', {
              validate: (v, toate) => v === toate.parolaNoua || 'Cele două parole noi nu sunt la fel.',
            })} />
        </Camp>
        <ButoaneFormular seSalveaza={seSalveaza} laRenunta={provizorie ? () => form.reset() : () => navigheaza(-1)} text="Schimbă parola" />
      </form>
    </div>
  )
}
