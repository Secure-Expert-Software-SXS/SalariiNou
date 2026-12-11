import { useForm } from 'react-hook-form'
import { Alegere, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Input } from '@/components/ui/input'
import type { Nomenclatoare } from '@/lib/angajati'
import { api } from '@/lib/api'
import { formatData, formatLei } from '@/lib/format'
import { esteNumar, numar, useTrimitere } from '@/lib/formular'
import { type LunaAngajat, type Prima, cheiLuna } from '@/lib/luna'
import { ListaLunii } from './comun'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'

interface Valori {
  tipPrimaId: string
  data: string
  valoare: string
}

/** Primele din lună (sume brute sau nete, după tipul din nomenclator). */
export function Prime({ l, nom, poateModifica }: { l: LunaAngajat; nom: Nomenclatoare; poateModifica: boolean }) {
  return (
    <ListaLunii
      marca={l.marca}
      cale="prime"
      randuri={l.prime}
      coloane={[
        { antet: 'Tipul', valoare: (r) => r.tip },
        { antet: 'Data', valoare: (r) => formatData(r.data) },
        { antet: 'Suma', cifre: true, valoare: (r) => `${formatLei(r.valoare)} lei` },
      ]}
      gol="Nicio primă în această lună."
      textAdauga="Adaugă o primă"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularPrima l={l} nom={nom} rand={r} gata={gata} />}
      descriere={(r) => `prima de ${formatLei(r.valoare)} lei`}
    />
  )
}

function FormularPrima({ l, nom, rand, gata }: { l: LunaAngajat; nom: Nomenclatoare; rand?: Prima; gata: () => void }) {
  const form = useForm<Valori>({
    defaultValues: {
      tipPrimaId: rand?.tipPrimaId ? String(rand.tipPrimaId) : nom.tipuriPrima.length === 1 ? String(nom.tipuriPrima[0].id) : '',
      data: rand?.data ?? l.luna,
      valoare: rand ? String(rand.valoare).replace('.', ',') : '',
    },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) => {
      const corp = { tipPrimaId: Number(v.tipPrimaId) || 0, data: v.data, valoare: numar(v.valoare) ?? 0 }
      const cale = `/api/spital/angajati/${l.marca}/prime`
      return rand ? api.put(`${cale}/${rand.id}`, corp) : api.post(cale, corp)
    },
    { deReincarcat: cheiLuna(l.marca), confirmare: rand ? 'Prima a fost modificată.' : 'Prima a fost adăugată.', dupa: gata },
  )
  const e = form.formState.errors

  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="tipPrimaId" eticheta="Tipul primei" eroare={e.tipPrimaId?.message} lat>
          <Alegere id="tipPrimaId" aria-invalid={!!e.tipPrimaId} {...form.register('tipPrimaId', { required: 'Alegeți tipul primei.' })}>
            <option value="">Alegeți tipul</option>
            {nom.tipuriPrima.map((t) => <option key={t.id} value={t.id}>{t.denumire}</option>)}
          </Alegere>
        </Camp>
        <Camp id="valoare" eticheta="Suma (lei)" eroare={e.valoare?.message}>
          <Input id="valoare" className="cifre h-9" inputMode="decimal" autoFocus aria-invalid={!!e.valoare} {...form.register('valoare', { required: 'Scrieți suma primei.', validate: esteNumar })} />
        </Camp>
        <Camp id="data" eticheta="Data" eroare={e.data?.message} explicatie="O zi din luna de lucru.">
          <InputData id="data" className="h-9" aria-invalid={!!e.data} {...form.register('data', { required: 'Scrieți data primei.', validate: esteData })} />
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează prima' : 'Adaugă prima'} />
    </form>
  )
}
