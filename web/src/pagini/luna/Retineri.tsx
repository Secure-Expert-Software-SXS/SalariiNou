import { useForm, useWatch } from 'react-hook-form'
import { Alegere, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Input } from '@/components/ui/input'
import type { Nomenclatoare } from '@/lib/angajati'
import { api } from '@/lib/api'
import { formatData, formatLei } from '@/lib/format'
import { esteNumar, numar, sauNull, useTrimitere } from '@/lib/formular'
import { type LunaAngajat, type Retinere, cheiLuna, numeModCalculRetinere } from '@/lib/luna'
import { ListaLunii } from './comun'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'

interface Valori {
  tipRetinereId: string
  valoare: string
  deLa: string
  panaLa: string
  comision: string
  act: string
  destinatar: string
}

const text = (n: number) => (n ? String(n).replace('.', ',') : '')

/** Reținerile care se aplică în lună (unele țin mai multe luni, până se încheie). */
export function Retineri({ l, nom, poateModifica }: { l: LunaAngajat; nom: Nomenclatoare; poateModifica: boolean }) {
  if (nom.tipuriRetinere.length === 0 && l.retineri.length === 0) {
    return (
      <p className="max-w-prose text-sm text-muted-foreground">
        Lista tipurilor de rețineri a spitalului e goală (rate, popriri, chirii, sindicat ...). Adăugați întâi tipurile în
        nomenclator; reținerea pentru sindicat se calculează singură, din fișa angajatului.
      </p>
    )
  }
  return (
    <ListaLunii
      marca={l.marca}
      cale="retineri"
      randuri={l.retineri}
      coloane={[
        { antet: 'Tipul', valoare: (r) => r.tip },
        {
          antet: 'Suma lunară',
          cifre: true,
          valoare: (r) => {
            if (r.modCalcul === 'SumaFixa') return `${formatLei(r.valoare)} lei`
            // Procentul vine din tipul reținerii (ex. „20% din venitul brut”); suma reală iese la calculul lunii.
            const procent = nom.tipuriRetinere.find((t) => t.id === r.tipRetinereId)?.procent
            const mod = numeModCalculRetinere[r.modCalcul]
            return procent && r.modCalcul !== 'DinProgramulVechi' ? `${formatLei(procent)}% ${mod.replace(/^procent /, '')}` : mod
          },
        },
        { antet: 'De la', valoare: (r) => formatData(r.deLa) },
        { antet: 'Până la', valoare: (r) => formatData(r.panaLa) || 'până se încheie' },
      ]}
      gol="Nicio reținere în această lună (în afară de cele calculate singure, ca sindicatul)."
      textAdauga="Adaugă o reținere"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularRetinere marca={l.marca} nom={nom} rand={r} gata={gata} />}
      descriere={(r) => `reținerea „${r.tip}”`}
      // O reținere începută într-o lună închisă se poate doar încheia (data de sfârșit).
      seModifica={() => true}
    />
  )
}

function FormularRetinere({ marca, nom, rand, gata }: { marca: number; nom: Nomenclatoare; rand?: Retinere; gata: () => void }) {
  const form = useForm<Valori>({
    defaultValues: {
      tipRetinereId: rand?.tipRetinereId ? String(rand.tipRetinereId) : '',
      valoare: rand ? text(rand.valoare) : '',
      deLa: rand?.deLa ?? '',
      panaLa: rand?.panaLa ?? '',
      comision: rand ? text(rand.comision) : '',
      act: rand?.act ?? '',
      destinatar: rand?.destinatar ?? '',
    },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) => {
      const corp = {
        // Lista e blocată la o reținere din luni închise (și atunci nu se trimite): tipul rămâne cel salvat.
        tipRetinereId: rand && !rand.modificabil ? rand.tipRetinereId : Number(v.tipRetinereId) || 0,
        valoare: numar(v.valoare) ?? 0,
        deLa: sauNull(v.deLa),
        panaLa: sauNull(v.panaLa),
        comision: numar(v.comision) ?? 0,
        act: sauNull(v.act),
        destinatar: sauNull(v.destinatar),
      }
      const cale = `/api/spital/angajati/${marca}/retineri`
      return rand ? api.put(`${cale}/${rand.id}`, corp) : api.post(cale, corp)
    },
    { deReincarcat: cheiLuna(marca), confirmare: rand ? 'Reținerea a fost modificată.' : 'Reținerea a fost adăugată.', dupa: gata },
  )
  const e = form.formState.errors
  const tipAles = useWatch({ control: form.control, name: 'tipRetinereId' })
  const tip = nom.tipuriRetinere.find((t) => String(t.id) === tipAles)
  const cuSuma = !tip || tip.modCalcul === 'SumaFixa'
  // Pentru o reținere începută într-o lună închisă se poate schimba doar data de sfârșit.
  const doarSfarsit = !!rand && !rand.modificabil

  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp
          id="tipRetinereId"
          eticheta="Tipul reținerii"
          eroare={e.tipRetinereId?.message}
          explicatie={tip && !cuSuma ? `${String(tip.procent).replace('.', ',')}%, ${numeModCalculRetinere[tip.modCalcul]}.` : undefined}
          lat
        >
          <Alegere
            id="tipRetinereId"
            aria-invalid={!!e.tipRetinereId}
            disabled={doarSfarsit}
            {...form.register('tipRetinereId', { required: 'Alegeți tipul reținerii.' })}
          >
            <option value="">Alegeți tipul</option>
            {nom.tipuriRetinere
              .filter((t) => t.modCalcul !== 'DinProgramulVechi' || String(t.id) === tipAles)
              .map((t) => <option key={t.id} value={t.id}>{t.denumire}</option>)}
          </Alegere>
        </Camp>
        {cuSuma && (
          <Camp id="valoare" eticheta="Suma lunară (lei)" eroare={e.valoare?.message}>
            <Input id="valoare" className="cifre h-9" inputMode="decimal" readOnly={doarSfarsit} aria-invalid={!!e.valoare} {...form.register('valoare', { validate: esteNumar })} />
          </Camp>
        )}
        <Camp id="comision" eticheta="Comision (lei)" eroare={e.comision?.message} explicatie="Ex. la popriri, pentru transfer.">
          <Input id="comision" className="cifre h-9" inputMode="decimal" readOnly={doarSfarsit} aria-invalid={!!e.comision} {...form.register('comision', { validate: esteNumar })} />
        </Camp>
        <Camp id="deLa" eticheta="De la" eroare={e.deLa?.message} explicatie="Gol: din luna de lucru.">
          <InputData id="deLa" className="h-9" readOnly={doarSfarsit} aria-invalid={!!e.deLa} {...form.register('deLa', { validate: esteData })} />
        </Camp>
        <Camp id="panaLa" eticheta="Până la" eroare={e.panaLa?.message} explicatie="Gol: până se încheie.">
          <InputData id="panaLa" className="h-9" aria-invalid={!!e.panaLa} {...form.register('panaLa', { validate: esteData })} />
        </Camp>
        <Camp id="act" eticheta="Actul (titlu executoriu, contract)" eroare={e.act?.message} lat>
          <Input id="act" className="h-9" readOnly={doarSfarsit} {...form.register('act')} />
        </Camp>
        <Camp id="destinatar" eticheta="Cui se virează" eroare={e.destinatar?.message} lat>
          <Input id="destinatar" className="h-9" readOnly={doarSfarsit} {...form.register('destinatar')} />
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează reținerea' : 'Adaugă reținerea'} />
    </form>
  )
}
