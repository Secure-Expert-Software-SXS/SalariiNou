import { Plus, Trash2 } from 'lucide-react'
import { useFieldArray, useForm } from 'react-hook-form'
import { Alegere, Bifa, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { sauNull, useTrimitere } from '@/lib/formular'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { type Nomenclatoare, type Persoana, type RudaIntretinere, numeRuda } from '@/lib/angajati'
import { api } from '@/lib/api'

interface Valori {
  cnp: string
  nume: string
  prenume: string
  numeAnterior: string
  initiala: string
  serieActIdentitate: string
  actEliberatDe: string
  dataActIdentitate: string
  strada: string
  numar: string
  bloc: string
  scara: string
  etaj: string
  apartament: string
  localitate: string
  judet: string
  telefon: string
  pensionar: boolean
  gradHandicapId: string
  persoaneIntretinere: { nume: string; prenume: string; cnp: string; ruda: RudaIntretinere; inIntretinere: boolean; laScoala: boolean }[]
}

/** Modificarea datelor personale (se aplică la toate contractele persoanei). */
export function EditarePersonale({ p, nom, gata }: { p: Persoana; nom?: Nomenclatoare; gata: () => void }) {
  const form = useForm<Valori>({
    defaultValues: {
      cnp: p.cnp,
      nume: p.nume,
      prenume: p.prenume,
      numeAnterior: p.numeAnterior,
      initiala: p.initiala,
      serieActIdentitate: p.serieActIdentitate,
      actEliberatDe: p.actEliberatDe,
      dataActIdentitate: p.dataActIdentitate ?? '',
      strada: p.strada,
      numar: p.numar,
      bloc: p.bloc,
      scara: p.scara,
      etaj: p.etaj,
      apartament: p.apartament,
      localitate: p.localitate,
      judet: p.judet,
      telefon: p.telefon,
      pensionar: p.pensionar,
      gradHandicapId: p.gradHandicapId ? String(p.gradHandicapId) : '',
      persoaneIntretinere: p.persoaneIntretinere.map(({ nume, prenume, cnp, ruda, inIntretinere, laScoala }) => ({
        nume,
        prenume,
        cnp,
        ruda,
        inIntretinere,
        laScoala,
      })),
    },
  })
  const persoane = useFieldArray({ control: form.control, name: 'persoaneIntretinere' })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) =>
      api.put(`/api/spital/persoane/${p.id}`, {
        ...v,
        dataActIdentitate: sauNull(v.dataActIdentitate),
        gradHandicapId: v.gradHandicapId ? Number(v.gradHandicapId) : null,
      }),
    { deReincarcat: [['angajat'], ['angajati']], dupa: gata },
  )
  const e = form.formState.errors
  const text = (nume: keyof Valori, eticheta: string, lat = false) => (
    <Camp id={nume} eticheta={eticheta} eroare={e[nume]?.message} lat={lat}>
      <Input id={nume} className="h-9" aria-invalid={!!e[nume]} {...form.register(nume)} />
    </Camp>
  )

  return (
    <form className="space-y-5" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="cnp" eticheta="CNP" eroare={e.cnp?.message}>
          <Input id="cnp" className="cifre h-9" inputMode="numeric" maxLength={13} aria-invalid={!!e.cnp} {...form.register('cnp')} />
        </Camp>
        {text('nume', 'Nume')}
        {text('prenume', 'Prenume')}
        {text('initiala', 'Inițiala tatălui')}
        {text('numeAnterior', 'Nume anterior')}
        {text('serieActIdentitate', 'Serie și număr act')}
        {text('actEliberatDe', 'Eliberat de')}
        <Camp id="dataActIdentitate" eticheta="Data eliberării" eroare={e.dataActIdentitate?.message}>
          <Input id="dataActIdentitate" type="date" className="h-9" {...form.register('dataActIdentitate')} />
        </Camp>
        {text('strada', 'Strada', true)}
        {text('numar', 'Număr')}
        {text('bloc', 'Bloc')}
        {text('scara', 'Scara')}
        {text('etaj', 'Etaj')}
        {text('apartament', 'Apartament')}
        {text('localitate', 'Localitate')}
        {text('judet', 'Județ')}
        {text('telefon', 'Telefon')}
        <Camp id="gradHandicapId" eticheta="Grad de handicap" eroare={e.gradHandicapId?.message}>
          <Alegere id="gradHandicapId" {...form.register('gradHandicapId')}>
            <option value="">Nu are</option>
            {nom?.gradeHandicap.map((g) => <option key={g.id} value={g.id}>{g.denumire}</option>)}
          </Alegere>
        </Camp>
        <div className="flex items-end">
          <Bifa id="pensionar" text="Pensionar" {...form.register('pensionar')} />
        </div>
      </GrilaCampuri>

      <fieldset className="space-y-3">
        <legend className="mb-2 font-medium">Persoane în întreținere</legend>
        {persoane.fields.length === 0 && <p className="text-sm text-muted-foreground">Nicio persoană în întreținere.</p>}
        {persoane.fields.map((f, i) => {
          const ei = e.persoaneIntretinere?.[i]
          const id = (camp: string) => `pi-${i}-${camp}`
          return (
            <div key={f.id} className="grid items-start gap-3 border-t pt-3 sm:grid-cols-[1fr_1fr_1fr_1fr_auto]">
              <Camp id={id('nume')} eticheta="Nume" eroare={ei?.nume?.message}>
                <Input id={id('nume')} className="h-9" aria-invalid={!!ei?.nume} {...form.register(`persoaneIntretinere.${i}.nume`)} />
              </Camp>
              <Camp id={id('prenume')} eticheta="Prenume" eroare={ei?.prenume?.message}>
                <Input id={id('prenume')} className="h-9" aria-invalid={!!ei?.prenume} {...form.register(`persoaneIntretinere.${i}.prenume`)} />
              </Camp>
              <Camp id={id('cnp')} eticheta="CNP" eroare={ei?.cnp?.message}>
                <Input id={id('cnp')} className="cifre h-9" inputMode="numeric" maxLength={13} aria-invalid={!!ei?.cnp} {...form.register(`persoaneIntretinere.${i}.cnp`)} />
              </Camp>
              <Camp id={id('ruda')} eticheta="Rudă">
                <Alegere id={id('ruda')} {...form.register(`persoaneIntretinere.${i}.ruda`)}>
                  {Object.entries(numeRuda).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
                </Alegere>
              </Camp>
              <Button
                type="button"
                variant="ghost"
                className="mt-6 h-9"
                aria-label={`Scoate persoana ${i + 1} din întreținere`}
                onClick={() => persoane.remove(i)}
              >
                <Trash2 />
              </Button>
              <div className="flex flex-wrap gap-x-6 sm:col-span-5">
                <Bifa id={id('in')} text="În întreținere (intră la deducere)" {...form.register(`persoaneIntretinere.${i}.inIntretinere`)} />
                <Bifa id={id('scoala')} text="Copil la școală (deducere suplimentară)" {...form.register(`persoaneIntretinere.${i}.laScoala`)} />
              </div>
            </div>
          )
        })}
        {(e.persoaneIntretinere?.root?.message ?? e.persoaneIntretinere?.message) && (
          <p className="text-sm text-destructive">{e.persoaneIntretinere?.root?.message ?? e.persoaneIntretinere?.message}</p>
        )}
        <Button
          type="button"
          variant="outline"
          className="h-9"
          onClick={() => persoane.append({ nume: '', prenume: '', cnp: '', ruda: 'Copil', inIntretinere: true, laScoala: false })}
        >
          <Plus />
          Adaugă o persoană
        </Button>
      </fieldset>

      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} />
    </form>
  )
}
