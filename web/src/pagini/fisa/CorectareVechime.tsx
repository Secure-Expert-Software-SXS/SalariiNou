import { FormProvider, useForm } from 'react-hook-form'
import { ButoaneFormular, ProblemeFormular } from '@/components/formular'
import { type Vechime, cheiAngajat } from '@/lib/angajati'
import { api } from '@/lib/api'
import { useTrimitere } from '@/lib/formular'
import { type ValoriVechime, dateVechime, valoriVechime } from '@/lib/valoriAngajat'
import { CampuriVechime } from './campuri'
import { primulCamp } from '@/lib/tastatura'

/** Corectarea vechimii în muncă (ex. o adeverință de vechime adusă după angajare). */
export function CorectareVechime({ marca, v, gata }: { marca: number; v: Vechime; gata: () => void }) {
  const form = useForm<ValoriVechime>({ defaultValues: valoriVechime(v) })
  const { trimite, seSalveaza, probleme } = useTrimitere(form, (x) => api.put(`/api/spital/angajati/${marca}/vechime`, dateVechime(x)), {
    deReincarcat: cheiAngajat(marca),
    dupa: gata,
  })
  return (
    <FormProvider {...form}>
      <form ref={primulCamp} className="space-y-5" onSubmit={trimite} noValidate>
        <ProblemeFormular probleme={probleme} />
        <CampuriVechime />
        <p className="max-w-prose text-sm text-muted-foreground">Gradația din luna de lucru se potrivește singură cu vechimea nouă.</p>
        <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text="Salvează vechimea" />
      </form>
    </FormProvider>
  )
}
