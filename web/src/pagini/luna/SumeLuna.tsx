import { useForm } from 'react-hook-form'
import { ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Input } from '@/components/ui/input'
import { api } from '@/lib/api'
import { esteNumar, numar, useTrimitere } from '@/lib/formular'
import { type LunaAngajat, type SumeLuna as Sume, cheiLuna } from '@/lib/luna'

type CampSuma = Exclude<keyof Sume, 'normaHranaManuala' | 'areBursa'>
type Valori = Record<CampSuma, string> & { normaHranaManuala: boolean }

interface Grupa {
  titlu: string
  explicatie?: string
  campuri: { camp: CampSuma; eticheta: string; doarCuBursa?: boolean }[]
}

const grupe: Grupa[] = [
  {
    titlu: 'Venituri de adăugat în luna aceasta',
    explicatie:
      'Diferențele de salariu sunt pentru lunile trecute (de exemplu o creștere aplicată retroactiv); cu minus, o sumă plătită în plus. ' +
      'Concediul compensat: zilele de concediu de odihnă neefectuate, plătite în bani (de obicei la încetare).',
    campuri: [
      { camp: 'premii', eticheta: 'Premii (lei)' },
      { camp: 'diferente', eticheta: 'Diferențe de salariu (lei)' },
      { camp: 'coCompensat', eticheta: 'Concediu compensat (lei)' },
    ],
  },
  {
    titlu: 'Spor suplimentar',
    explicatie: 'Rămâne și în lunile următoare, până îl schimbați.',
    campuri: [
      { camp: 'procentSporSuplimentar', eticheta: 'Procent din salariu (%)' },
      { camp: 'sporSuplimentarFix', eticheta: 'Sumă fixă (lei)' },
    ],
  },
  {
    titlu: 'La plată',
    explicatie: 'Se adaugă la suma de plată (cu minus, se scad), fără impozit și contribuții.',
    campuri: [
      { camp: 'diferenteNet', eticheta: 'Diferențe la net (lei)' },
      { camp: 'diferenteBursa', eticheta: 'Diferențe la bursă (lei)', doarCuBursa: true },
    ],
  },
  {
    titlu: 'Impozit',
    explicatie: 'Se adaugă la impozitul calculat (diferența de impozit poate avea și minus).',
    campuri: [
      { camp: 'impozitDiferenta', eticheta: 'Diferență de impozit (lei)' },
      { camp: 'impozitNormaHranaSuplimentar', eticheta: 'În plus, pe norma de hrană (lei)' },
    ],
  },
]

const campuri: CampSuma[] = [...grupe.flatMap((g) => g.campuri.map((c) => c.camp)), 'normaHrana']
const text = (n: number) => (n ? String(n).replace('.', ',') : '')

/**
 * Sumele lunii scrise de mână (în programul vechi, câmpurile din fișa lunii): premii, diferențe, concediul compensat,
 * sporul suplimentar, corecțiile la net și la impozit, norma de hrană. Un singur formular pentru toată luna.
 */
export function SumeLuna({ l, poateModifica }: { l: LunaAngajat; poateModifica: boolean }) {
  if (!l.sume) {
    return <p className="text-muted-foreground">Angajatul nu e activ în această lună, deci nu are sume de scris.</p>
  }
  return <FormularSume key={JSON.stringify(l.sume)} l={l} sume={l.sume} poateModifica={poateModifica} />
}

function FormularSume({ l, sume, poateModifica }: { l: LunaAngajat; sume: Sume; poateModifica: boolean }) {
  const initiale = { ...Object.fromEntries(campuri.map((c) => [c, text(sume[c])])), normaHranaManuala: sume.normaHranaManuala } as Valori
  const form = useForm<Valori>({ defaultValues: initiale })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) =>
      api.put(`/api/spital/angajati/${l.marca}/sume-luna`, {
        luna: l.luna,
        // Câmpurile goale sunt 0 (textul care nu e număr e oprit înainte, la câmp).
        ...Object.fromEntries(campuri.map((c) => [c, numar(v[c]) ?? 0])),
        // Diferențele de concediu medical se scriu acum pe certificat (ANAF le cere acolo); cele vechi rămân cum sunt.
        diferentaCMUnitate: sume.diferentaCMUnitate,
        diferentaCMAsigurari: sume.diferentaCMAsigurari,
        normaHranaManuala: v.normaHranaManuala,
        normaHrana: v.normaHranaManuala ? (numar(v.normaHrana) ?? 0) : 0,
      }),
    { deReincarcat: cheiLuna(l.marca), confirmare: 'Sumele lunii au fost salvate.' },
  )
  const e = form.formState.errors
  const blocat = !poateModifica
  const manuala = form.watch('normaHranaManuala')

  const intrare = (c: CampSuma, dezactivat = false) => (
    <Input
      id={`sume-${c}`}
      className="cifre h-9"
      inputMode="decimal"
      placeholder="0"
      readOnly={blocat || dezactivat}
      aria-invalid={!!e[c]}
      {...form.register(c, { validate: esteNumar })}
    />
  )

  return (
    <form className="space-y-6" onSubmit={trimite} noValidate>
      <p className="max-w-prose text-sm text-muted-foreground">
        Sumele care nu se calculează din pontaj, concedii sau gărzi. Se scriu în lei întregi; un câmp gol înseamnă zero. Afară de
        sporul suplimentar, țin doar de luna aceasta.
      </p>
      <p className="max-w-prose text-sm text-muted-foreground">
        O diferență de indemnizație pentru o lună trecută (de exemplu procentul crescut la un certificat în continuare) se scrie
        pe certificatul medical plătit în luna aceasta, la Concedii medicale.
      </p>
      {(sume.diferentaCMUnitate !== 0 || sume.diferentaCMAsigurari !== 0) && (
        <p className="max-w-prose text-sm">
          Diferență de concediu medical adusă din programul vechi: {text(sume.diferentaCMUnitate) || '0'} lei de la spital,{' '}
          {text(sume.diferentaCMAsigurari) || '0'} lei din FNUASS.
        </p>
      )}
      <ProblemeFormular probleme={probleme} />
      {grupe.map((g) => (
        <fieldset key={g.titlu} className="space-y-3">
          <legend className="mb-2 text-sm font-medium">{g.titlu}</legend>
          {g.explicatie && <p className="-mt-1 max-w-prose text-sm text-muted-foreground">{g.explicatie}</p>}
          <GrilaCampuri>
            {g.campuri.filter((c) => !c.doarCuBursa || sume.areBursa).map((c) => (
              <Camp key={c.camp} id={`sume-${c.camp}`} eticheta={c.eticheta} eroare={e[c.camp]?.message}>
                {intrare(c.camp)}
              </Camp>
            ))}
          </GrilaCampuri>
        </fieldset>
      ))}
      <fieldset className="space-y-3">
        <legend className="mb-2 text-sm font-medium">Norma de hrană</legend>
        <label className="flex items-start gap-2 text-sm">
          <input type="checkbox" className="mt-0.5 size-4 accent-primary" disabled={blocat} {...form.register('normaHranaManuala')} />
          <span>
            Scriu norma de hrană de mână
            <span className="block text-muted-foreground">Altfel se calculează singură, din zilele lucrate.</span>
          </span>
        </label>
        {manuala && (
          <GrilaCampuri>
            <Camp id="sume-normaHrana" eticheta="Norma de hrană (lei)" eroare={e.normaHrana?.message}>
              {intrare('normaHrana')}
            </Camp>
          </GrilaCampuri>
        )}
      </fieldset>
      {!blocat && (
        <div className="flex flex-wrap items-center gap-3">
          <ButoaneFormular seSalveaza={seSalveaza} laRenunta={() => form.reset(initiale)} text="Salvează sumele lunii" />
          {form.formState.isDirty && <span className="text-sm text-muted-foreground">Modificări nesalvate.</span>}
        </div>
      )}
    </form>
  )
}
