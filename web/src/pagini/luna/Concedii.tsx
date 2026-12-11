import { useForm } from 'react-hook-form'
import { Alegere, Bifa, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Input } from '@/components/ui/input'
import type { Nomenclatoare } from '@/lib/angajati'
import { api } from '@/lib/api'
import { formatData } from '@/lib/format'
import { esteNumar, numar, useTrimitere } from '@/lib/formular'
import { type Concediu, type LunaAngajat, cheiLuna } from '@/lib/luna'
import { ListaLunii } from './comun'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'

interface Valori {
  tipConcediuId: string
  deLa: string
  panaLa: string
  dinAnulTrecut: boolean
  marcaInlocuitor: string
}

/** Concediile de odihnă și celelalte absențe cu perioadă (fără concediile medicale). */
export function Concedii({ l, nom, poateModifica }: { l: LunaAngajat; nom: Nomenclatoare; poateModifica: boolean }) {
  return (
    <ListaLunii
      marca={l.marca}
      cale="concedii"
      randuri={l.concedii}
      coloane={[
        { antet: 'Tipul', valoare: (r) => r.tip + (r.dinAnulTrecut ? ' (din anul trecut)' : '') },
        { antet: 'De la', valoare: (r) => formatData(r.deLa) },
        { antet: 'Până la', valoare: (r) => formatData(r.panaLa) },
        { antet: 'Zile lucrătoare', cifre: true, valoare: (r) => r.zileLucratoare },
      ]}
      gol="Niciun concediu în această lună."
      textAdauga="Adaugă un concediu"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularConcediu marca={l.marca} nom={nom} rand={r} gata={gata} />}
      descriere={(r) => `concediul de la ${formatData(r.deLa)} până la ${formatData(r.panaLa)}`}
    />
  )
}

function FormularConcediu({ marca, nom, rand, gata }: { marca: number; nom: Nomenclatoare; rand?: Concediu; gata: () => void }) {
  const form = useForm<Valori>({
    defaultValues: {
      tipConcediuId: rand ? String(rand.tipConcediuId) : '',
      deLa: rand?.deLa ?? '',
      panaLa: rand?.panaLa ?? '',
      dinAnulTrecut: rand?.dinAnulTrecut ?? false,
      marcaInlocuitor: rand?.marcaInlocuitor ? String(rand.marcaInlocuitor) : '',
    },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) => {
      const corp = {
        tipConcediuId: Number(v.tipConcediuId) || 0,
        deLa: v.deLa,
        panaLa: v.panaLa,
        dinAnulTrecut: v.dinAnulTrecut,
        marcaInlocuitor: numar(v.marcaInlocuitor),
      }
      const cale = `/api/spital/angajati/${marca}/concedii`
      return rand ? api.put(`${cale}/${rand.id}`, corp) : api.post(cale, corp)
    },
    { deReincarcat: cheiLuna(marca), confirmare: rand ? 'Concediul a fost modificat.' : 'Concediul a fost adăugat.', dupa: gata },
  )
  const e = form.formState.errors

  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="tipConcediuId" eticheta="Tipul concediului" eroare={e.tipConcediuId?.message} lat>
          <Alegere id="tipConcediuId" aria-invalid={!!e.tipConcediuId} {...form.register('tipConcediuId', { required: 'Alegeți tipul concediului.' })}>
            <option value="">Alegeți tipul</option>
            {nom.tipuriConcediu.map((t) => <option key={t.id} value={t.id}>{t.denumire}</option>)}
          </Alegere>
        </Camp>
        <Camp id="deLa" eticheta="De la" eroare={e.deLa?.message}>
          <InputData id="deLa" className="h-9" aria-invalid={!!e.deLa} {...form.register('deLa', { required: 'Scrieți prima zi a concediului.', validate: esteData })} />
        </Camp>
        <Camp id="panaLa" eticheta="Până la (inclusiv)" eroare={e.panaLa?.message}>
          <InputData id="panaLa" className="h-9" aria-invalid={!!e.panaLa} {...form.register('panaLa', { required: 'Scrieți ultima zi a concediului.', validate: esteData })} />
        </Camp>
        <Camp id="marcaInlocuitor" eticheta="Înlocuit de (marca)" eroare={e.marcaInlocuitor?.message} explicatie="Opțional.">
          <Input id="marcaInlocuitor" className="cifre h-9" inputMode="numeric" aria-invalid={!!e.marcaInlocuitor} {...form.register('marcaInlocuitor', { validate: esteNumar })} />
        </Camp>
        <div className="flex items-end sm:col-span-2">
          <Bifa id="dinAnulTrecut" text="Din zilele rămase de anul trecut" {...form.register('dinAnulTrecut')} />
        </div>
      </GrilaCampuri>
      <p className="max-w-prose text-sm text-muted-foreground">
        Zilele lucrătoare se socotesc singure, din calendarul cu sărbători. Un concediu se poate trece și pentru lunile următoare.
      </p>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează concediul' : 'Adaugă concediul'} />
    </form>
  )
}
