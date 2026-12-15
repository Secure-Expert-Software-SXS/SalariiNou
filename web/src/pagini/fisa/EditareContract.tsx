import { FormProvider, useForm } from 'react-hook-form'
import { ButoaneFormular, ProblemeFormular } from '@/components/formular'
import { type Contract, type Nomenclatoare, cheiAngajat } from '@/lib/angajati'
import { api } from '@/lib/api'
import { useTrimitere } from '@/lib/formular'
import { type ValoriContract, dateContract, valoriContract } from '@/lib/valoriAngajat'
import { CampuriContract } from './campuri'
import { primulCamp } from '@/lib/tastatura'

/** Modificarea datelor contractului care nu țin de o perioadă (banca, contul, sindicatul, scutirile...). */
export function EditareContract({ marca, c, nom, gata }: { marca: number; c: Contract; nom?: Nomenclatoare; gata: () => void }) {
  const form = useForm<ValoriContract>({ defaultValues: valoriContract(c) })
  const { trimite, seSalveaza, probleme } = useTrimitere(form, (v) => api.put(`/api/spital/angajati/${marca}/contract`, dateContract(v)), {
    deReincarcat: cheiAngajat(marca),
    dupa: gata,
  })
  return (
    <FormProvider {...form}>
      <form ref={primulCamp} className="space-y-5" onSubmit={trimite} noValidate>
        <ProblemeFormular probleme={probleme} />
        <CampuriContract nom={nom} />
        <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} />
      </form>
    </FormProvider>
  )
}
