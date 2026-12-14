import { useForm } from 'react-hook-form'
import { ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Input } from '@/components/ui/input'
import { api } from '@/lib/api'
import { formatData } from '@/lib/format'
import { esteNumar, numar, useTrimitere } from '@/lib/formular'
import { type LunaAngajat, type OreSpeciale, type Perioada, cheiLuna } from '@/lib/luna'

type Camp = 'oreNoapte' | 'ore150' | 'ore200' | 'ore300' | 'oreDuble' | 'zileAbsente' | 'zileAbsenteNemotivate' | 'zileNelucrate' | 'orePenalizare' | 'zileRepaos'
type Valori = Record<Camp, string>

const grupe: { titlu: string; campuri: [Camp, string][] }[] = [
  {
    titlu: 'Ore suplimentare și de noapte',
    campuri: [
      ['oreNoapte', 'Ore de noapte'],
      ['ore150', 'Ore suplimentare 150%'],
      ['ore200', 'Ore suplimentare 200%'],
      ['ore300', 'Ore suplimentare 300%'],
      ['oreDuble', 'Ore plătite dublu'],
      ['zileRepaos', 'Zile de repaus lucrate (OUG 63)'],
    ],
  },
  {
    titlu: 'Absențe',
    campuri: [
      ['zileAbsente', 'Zile absente'],
      ['zileAbsenteNemotivate', 'Zile absențe nemotivate'],
      ['zileNelucrate', 'Zile nelucrate'],
      ['orePenalizare', 'Ore de penalizare'],
    ],
  },
]

const toate = grupe.flatMap((g) => g.campuri.map(([c]) => c))
const text = (n: number) => (n ? String(n).replace('.', ',') : '')

/**
 * Pontajul lunii: doar excepțiile (zilele lucrate normal se iau din calendar, iar concediile din secțiunile lor).
 * Dacă salariul se schimbă în timpul lunii, orele se scriu separat pentru fiecare parte a lunii.
 */
export function Pontaj({ l, poateModifica }: { l: LunaAngajat; poateModifica: boolean }) {
  const mai = l.perioadePontaj.length > 1
  return (
    <div className="space-y-6">
      <p className="max-w-prose text-sm text-muted-foreground">
        Zilele lucrate normal nu se scriu: se iau din calendar, iar concediile și gărzile din secțiunile lor. Aici se scriu doar
        orele în plus și absențele.
        {mai && ' Salariul se schimbă în timpul lunii, așa că orele se scriu separat pentru fiecare parte a lunii.'}
      </p>
      {l.perioadePontaj.map((p) => {
        const rand = l.oreSpeciale.find((o) => o.deLa !== null && o.deLa >= p.deLa && o.deLa <= p.panaLa)
        return (
          <section key={p.deLa} className="space-y-3">
            {mai && (
              <h3 className="font-medium">
                De la {formatData(p.deLa)} până la {formatData(p.panaLa)}
              </h3>
            )}
            <FormularPontaj key={rand ? `${rand.id}-${JSON.stringify(rand)}` : p.deLa} l={l} p={p} rand={rand} poateModifica={poateModifica} />
          </section>
        )
      })}
    </div>
  )
}

function FormularPontaj({ l, p, rand, poateModifica }: { l: LunaAngajat; p: Perioada; rand?: OreSpeciale; poateModifica: boolean }) {
  const initiale = Object.fromEntries(toate.map((c) => [c, rand ? text(rand[c]) : ''])) as Valori
  const form = useForm<Valori>({ defaultValues: initiale })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) =>
      api.put(`/api/spital/angajati/${l.marca}/ore-speciale`, {
        luna: l.luna,
        deLa: p.deLa,
        panaLa: p.panaLa,
        // Câmpurile goale sunt 0 (textul care nu e număr e oprit înainte, la câmp).
        ...Object.fromEntries(toate.map((c) => [c, numar(v[c]) ?? 0])),
      }),
    { deReincarcat: cheiLuna(l.marca), confirmare: 'Pontajul a fost salvat.' },
  )
  const e = form.formState.errors
  const blocat = !poateModifica || (rand ? !rand.modificabil : !l.modificabila)

  return (
    <form className="space-y-5" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      {grupe.map((g) => (
        <fieldset key={g.titlu} className="space-y-3">
          <legend className="mb-2 text-sm font-medium">{g.titlu}</legend>
          <GrilaCampuri>
            {g.campuri.map(([c, eticheta]) => (
              <Camp key={c} id={`${p.deLa}-${c}`} eticheta={eticheta} eroare={e[c]?.message}>
                <Input
                  id={`${p.deLa}-${c}`}
                  className="cifre h-9"
                  inputMode="decimal"
                  placeholder="0"
                  readOnly={blocat}
                  aria-invalid={!!e[c]}
                  {...form.register(c, { validate: esteNumar })}
                />
              </Camp>
            ))}
          </GrilaCampuri>
        </fieldset>
      ))}
      {!blocat && (
        <div className="flex flex-wrap items-center gap-3">
          <ButoaneFormular seSalveaza={seSalveaza} laRenunta={() => form.reset(initiale)} text="Salvează pontajul" />
          {form.formState.isDirty && <span className="text-sm text-muted-foreground">Modificări nesalvate.</span>}
        </div>
      )}
    </form>
  )
}
