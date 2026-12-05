import { useForm } from 'react-hook-form'
import { ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { numar, useTrimitere } from '@/lib/formular'
import { Input } from '@/components/ui/input'
import { type Vechime, cheiAngajat } from '@/lib/angajati'
import { api } from '@/lib/api'

interface Valori {
  ani: string
  luni: string
  zile: string
  laData: string
}

/** Corectarea vechimii în muncă (ex. o adeverință de vechime adusă după angajare). */
export function CorectareVechime({ marca, v, gata }: { marca: number; v: Vechime; gata: () => void }) {
  const form = useForm<Valori>({
    defaultValues: { ani: String(v.ani), luni: String(v.luni), zile: String(v.zile), laData: v.laData ?? '' },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (x) =>
      api.put(`/api/spital/angajati/${marca}/vechime`, {
        ani: numar(x.ani) ?? -1,
        luni: numar(x.luni) ?? -1,
        zile: numar(x.zile) ?? -1,
        laData: x.laData || null,
      }),
    { deReincarcat: cheiAngajat(marca), dupa: gata },
  )
  const e = form.formState.errors
  const cifra = (nume: 'ani' | 'luni' | 'zile', eticheta: string) => (
    <Camp id={nume} eticheta={eticheta} eroare={e[nume]?.message}>
      <Input id={nume} className="cifre h-9" inputMode="numeric" aria-invalid={!!e[nume]} {...form.register(nume)} />
    </Camp>
  )
  return (
    <form className="space-y-5" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        {cifra('ani', 'Ani')}
        {cifra('luni', 'Luni')}
        {cifra('zile', 'Zile')}
        <Camp id="laData" eticheta="La data" explicatie="Gol înseamnă data angajării.">
          <Input id="laData" type="date" className="h-9" {...form.register('laData')} />
        </Camp>
      </GrilaCampuri>
      <p className="max-w-prose text-sm text-muted-foreground">
        Gradația din luna de lucru se potrivește singură cu vechimea nouă.
      </p>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text="Salvează vechimea" />
    </form>
  )
}
