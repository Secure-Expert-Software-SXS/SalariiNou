import { FormProvider, useForm } from 'react-hook-form'
import { ButoaneFormular, Camp, ProblemeFormular } from '@/components/formular'
import { type FisaAngajat, type Nomenclatoare, cheiAngajat } from '@/lib/angajati'
import { api } from '@/lib/api'
import { formatData } from '@/lib/format'
import { useTrimitere } from '@/lib/formular'
import { type ValoriIncadrare, dateIncadrare, valoriIncadrare } from '@/lib/valoriAngajat'
import { CampuriIncadrare } from './campuri'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'
import { primulCamp } from '@/lib/tastatura'

type Valori = ValoriIncadrare & { deLa: string }

/**
 * Schimbarea încadrării sau a salariului de la o dată: perioada de dinainte se încheie singură în ziua precedentă.
 * Formularul pornește de la încadrarea și salariul de acum; se schimbă doar ce e nou.
 */
export function SchimbareIncadrare({ f, nom, lunaDeLucru, gata }: { f: FisaAngajat; nom?: Nomenclatoare; lunaDeLucru?: string; gata: () => void }) {
  const form = useForm<Valori>({ defaultValues: { deLa: lunaDeLucru ?? '', ...valoriIncadrare(f.incadrari.at(-1), f.salarii.at(-1)) } })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    ({ deLa, ...v }) => api.post(`/api/spital/angajati/${f.marca}/incadrari`, { deLa: deLa || null, incadrare: dateIncadrare(v) }),
    { deReincarcat: cheiAngajat(f.marca), dupa: gata },
  )
  const eroare = form.formState.errors.deLa?.message

  return (
    <FormProvider {...form}>
      <form ref={primulCamp} className="space-y-5" onSubmit={trimite} noValidate>
        <ProblemeFormular probleme={probleme} />
        <CampuriIncadrare
          nom={nom}
          inainte={
            <Camp
              id="deLa"
              eticheta="Se aplică de la"
              eroare={eroare}
              explicatie={lunaDeLucru ? `Cel mai devreme ${formatData(lunaDeLucru)} (luna de lucru).` : undefined}
            >
              <InputData id="deLa" className="h-9" aria-invalid={!!eroare} {...form.register('deLa', { required: 'Scrieți data de la care se aplică.', validate: esteData })} />
            </Camp>
          }
        />
        <p className="max-w-prose text-sm text-muted-foreground">
          Încadrarea de dinainte se încheie singură în ziua precedentă. Dacă există deja o schimbare de la aceeași dată, ea se corectează.
        </p>
        <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text="Salvează schimbarea" />
      </form>
    </FormProvider>
  )
}
