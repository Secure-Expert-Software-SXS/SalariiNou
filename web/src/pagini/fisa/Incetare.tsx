import { useForm } from 'react-hook-form'
import { ButoaneFormular, Camp, ProblemeFormular } from '@/components/formular'
import { useTrimitere } from '@/lib/formular'
import { type FisaAngajat, cheiAngajat } from '@/lib/angajati'
import { api } from '@/lib/api'
import { formatData } from '@/lib/format'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'
import { primulCamp } from '@/lib/tastatura'

/**
 * Încetarea contractului (ultima zi lucrată) sau anularea unei încetări greșite. Nimic nu se șterge: angajatul rămâne
 * în listă, la „Toți, cu cei plecați”.
 */
export function Incetare({ f, gata }: { f: FisaAngajat; gata: () => void }) {
  const plecat = f.contract.dataIncetare !== null
  const form = useForm<{ dataIncetare: string }>({ defaultValues: { dataIncetare: f.contract.dataIncetare ?? '' } })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) => api.post(`/api/spital/angajati/${f.marca}/incetare`, { data: v.dataIncetare || null }),
    {
      deReincarcat: cheiAngajat(f.marca),
      confirmare: plecat ? 'Data încetării a fost salvată.' : 'Contractul a fost încetat.',
      dupa: gata,
    },
  )
  const anuleaza = useTrimitere(
    form,
    () => api.post(`/api/spital/angajati/${f.marca}/incetare`, { data: null }),
    { deReincarcat: cheiAngajat(f.marca), confirmare: 'Încetarea a fost anulată.', dupa: gata },
  )
  const e = form.formState.errors

  return (
    <section className="space-y-4 rounded-lg border border-destructive/30 bg-card p-5">
      <div className="space-y-1">
        <h2 className="text-base">{plecat ? 'Încetarea contractului' : 'Încetează contractul'}</h2>
        <p className="max-w-prose text-sm text-muted-foreground">
          {plecat
            ? `Contractul încetează la ${formatData(f.contract.dataIncetare)}. Puteți corecta data sau anula încetarea, cât timp luna ei nu e închisă.`
            : 'Scrieți ultima zi lucrată. Angajatul nu se șterge: rămâne în listă, la „Toți, cu cei plecați”, cu tot istoricul.'}
        </p>
      </div>
      <form ref={primulCamp} className="space-y-4" onSubmit={trimite} noValidate>
        <ProblemeFormular probleme={[...probleme, ...anuleaza.probleme]} />
        <div className="max-w-xs">
          <Camp id="dataIncetare" eticheta="Ultima zi lucrată" eroare={e.dataIncetare?.message}>
            <InputData id="dataIncetare" className="h-9" aria-invalid={!!e.dataIncetare} {...form.register('dataIncetare', { required: 'Scrieți data încetării.', validate: esteData })} />
          </Camp>
        </div>
        <ButoaneFormular seSalveaza={seSalveaza || anuleaza.seSalveaza} laRenunta={gata} text={plecat ? 'Salvează data' : 'Încetează contractul'} />
        {plecat && (
          <button
            type="button"
            className="text-sm text-destructive underline-offset-4 hover:underline focus-visible:underline"
            disabled={anuleaza.seSalveaza}
            onClick={() => void anuleaza.trimite()}
          >
            Anulează încetarea
          </button>
        )}
      </form>
    </section>
  )
}
