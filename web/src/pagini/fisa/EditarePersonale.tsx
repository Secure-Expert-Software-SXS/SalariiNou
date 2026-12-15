import { FormProvider, useForm } from 'react-hook-form'
import { ButoaneFormular, ProblemeFormular } from '@/components/formular'
import type { Nomenclatoare, Persoana } from '@/lib/angajati'
import { api } from '@/lib/api'
import { useTrimitere } from '@/lib/formular'
import { type ValoriPersonale, datePersonale, valoriPersonale } from '@/lib/valoriAngajat'
import { CampuriPersonale } from './campuri'
import { primulCamp } from '@/lib/tastatura'

/** Modificarea datelor personale (se aplică la toate contractele persoanei). */
export function EditarePersonale({ p, nom, gata }: { p: Persoana; nom?: Nomenclatoare; gata: () => void }) {
  const form = useForm<ValoriPersonale>({ defaultValues: valoriPersonale(p) })
  const { trimite, seSalveaza, probleme } = useTrimitere(form, (v) => api.put(`/api/spital/persoane/${p.id}`, datePersonale(v)), {
    deReincarcat: [['angajat'], ['angajati']],
    dupa: gata,
  })
  return (
    <FormProvider {...form}>
      <form ref={primulCamp} className="space-y-5" onSubmit={trimite} noValidate>
        <ProblemeFormular probleme={probleme} />
        <CampuriPersonale nom={nom} />
        <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} />
      </form>
    </FormProvider>
  )
}
