import { useForm } from 'react-hook-form'
import { Alegere, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Input } from '@/components/ui/input'
import type { Nomenclatoare } from '@/lib/angajati'
import { api } from '@/lib/api'
import { formatData, formatLei } from '@/lib/format'
import { esteNumar, numar, useTrimitere } from '@/lib/formular'
import { type Garda, type LunaAngajat, cheiLuna } from '@/lib/luna'
import { ListaLunii } from './comun'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'

interface Valori {
  tipGardaId: string
  data: string
  nrOre: string
  valoareSuplimentara: string
  nrLiniiOug63: string
}

const text = (n: number) => (n ? String(n).replace('.', ',') : '')

/** Gărzile din lună, câte un rând pe zi. La adăugare formularul rămâne deschis pentru garda următoare. */
export function Garzi({ l, nom, poateModifica }: { l: LunaAngajat; nom: Nomenclatoare; poateModifica: boolean }) {
  const totalOre = l.garzi.reduce((s, g) => s + g.nrOre, 0)
  return (
    <div className="space-y-3">
      {l.garzi.length > 0 && (
        <p className="cifre text-sm text-muted-foreground">
          {l.garzi.length === 1 ? 'O gardă' : `${l.garzi.length} gărzi`}, {text(totalOre)} ore în total.
        </p>
      )}
      <ListaLunii
        marca={l.marca}
        cale="garzi"
        randuri={[...l.garzi].sort((a, b) => (a.data ?? '').localeCompare(b.data ?? ''))}
        coloane={[
          { antet: 'Data', valoare: (r) => formatData(r.data) },
          { antet: 'Tipul', valoare: (r) => r.tip },
          { antet: 'Ore', cifre: true, valoare: (r) => text(r.nrOre) },
          { antet: 'Sumă în plus', cifre: true, valoare: (r) => (r.valoareSuplimentara ? `${formatLei(r.valoareSuplimentara)} lei` : '') },
          { antet: 'Linii OUG 63', cifre: true, valoare: (r) => r.nrLiniiOug63 || '' },
        ]}
        gol="Nicio gardă în această lună."
        textAdauga="Adaugă o gardă"
        poateModifica={poateModifica}
        formular={(r, gata) => <FormularGarda marca={l.marca} nom={nom} rand={r} gata={gata} />}
        descriere={(r) => `garda din ${formatData(r.data)}`}
      />
    </div>
  )
}

function FormularGarda({ marca, nom, rand, gata }: { marca: number; nom: Nomenclatoare; rand?: Garda; gata: () => void }) {
  const form = useForm<Valori>({
    defaultValues: {
      tipGardaId: rand ? String(rand.tipGardaId) : '',
      data: rand?.data ?? '',
      nrOre: rand ? text(rand.nrOre) : '',
      valoareSuplimentara: rand ? text(rand.valoareSuplimentara) : '',
      nrLiniiOug63: rand ? text(rand.nrLiniiOug63) : '',
    },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) => {
      const corp = {
        tipGardaId: Number(v.tipGardaId) || 0,
        data: v.data,
        nrOre: numar(v.nrOre) ?? 0,
        valoareSuplimentara: numar(v.valoareSuplimentara) ?? 0,
        nrLiniiOug63: numar(v.nrLiniiOug63) ?? 0,
      }
      const cale = `/api/spital/angajati/${marca}/garzi`
      return rand ? api.put(`${cale}/${rand.id}`, corp) : api.post(cale, corp)
    },
    {
      deReincarcat: cheiLuna(marca),
      confirmare: rand ? 'Garda a fost modificată.' : 'Garda a fost adăugată.',
      dupa: () => {
        if (rand) return gata()
        // Gărzile se scriu de obicei una după alta: rămân tipul și orele, se schimbă doar ziua.
        form.reset({ ...form.getValues(), data: '' })
        // După ce formularul s-a redesenat (altfel cursorul rămâne unde era).
        setTimeout(() => form.setFocus('data'), 0)
      },
    },
  )
  const e = form.formState.errors

  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="data" eticheta="Ziua" eroare={e.data?.message}>
          <InputData id="data" className="h-9" autoFocus aria-invalid={!!e.data} {...form.register('data', { required: 'Scrieți ziua gărzii.', validate: esteData })} />
        </Camp>
        <Camp id="tipGardaId" eticheta="Tipul gărzii" eroare={e.tipGardaId?.message}>
          <Alegere id="tipGardaId" aria-invalid={!!e.tipGardaId} {...form.register('tipGardaId', { required: 'Alegeți tipul gărzii.' })}>
            <option value="">Alegeți tipul</option>
            {nom.tipuriGarda.map((t) => <option key={t.id} value={t.id}>{t.denumire}</option>)}
          </Alegere>
        </Camp>
        <Camp id="nrOre" eticheta="Ore" eroare={e.nrOre?.message}>
          <Input id="nrOre" className="cifre h-9" inputMode="decimal" aria-invalid={!!e.nrOre} {...form.register('nrOre', { required: 'Scrieți orele gărzii.', validate: esteNumar })} />
        </Camp>
        <Camp id="valoareSuplimentara" eticheta="Sumă în plus (lei)" eroare={e.valoareSuplimentara?.message} explicatie="De obicei goală.">
          <Input id="valoareSuplimentara" className="cifre h-9" inputMode="decimal" aria-invalid={!!e.valoareSuplimentara} {...form.register('valoareSuplimentara', { validate: esteNumar })} />
        </Camp>
        <Camp id="nrLiniiOug63" eticheta="Linii de gardă (OUG 63/2023)" eroare={e.nrLiniiOug63?.message} explicatie="Doar unde se aplică.">
          <Input id="nrLiniiOug63" className="cifre h-9" inputMode="numeric" aria-invalid={!!e.nrLiniiOug63} {...form.register('nrLiniiOug63', { validate: esteNumar })} />
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular
        seSalveaza={seSalveaza}
        laRenunta={gata}
        text={rand ? 'Salvează garda' : 'Adaugă garda'}
      />
    </form>
  )
}
