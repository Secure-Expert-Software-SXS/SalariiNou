import { Plus } from 'lucide-react'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { Alegere, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { esteNumar, numar, useTrimitere } from '@/lib/formular'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { type FisaAngajat, type Nomenclatoare, type SporAcordat, cheiAngajat } from '@/lib/angajati'
import { api } from '@/lib/api'
import { formatData, formatLei } from '@/lib/format'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'
import { primulCamp } from '@/lib/tastatura'

interface Valori {
  sporId: string
  valoare: string
  deLa: string
  panaLa: string
}

/** Sporurile acordate: lista, acordarea unui spor și modificarea sau încheierea unuia. */
export function SporuriFisa({ f, nom, poateModifica }: { f: FisaAngajat; nom?: Nomenclatoare; poateModifica: boolean }) {
  // null = nimic deschis; „nou” = acordare; un număr = sporul acordat care se modifică.
  const [deschis, setDeschis] = useState<'nou' | number | null>(null)

  return (
    <section className="space-y-4 rounded-lg border bg-card p-5">
      {f.sporuri.length === 0 ? (
        <p className="text-sm text-muted-foreground">Angajatul nu are sporuri acordate.</p>
      ) : (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Sporul</TableHead>
              <TableHead className="text-right">Suma</TableHead>
              <TableHead>De la</TableHead>
              <TableHead>Până la</TableHead>
              {poateModifica && <TableHead><span className="sr-only">Acțiuni</span></TableHead>}
            </TableRow>
          </TableHeader>
          <TableBody>
            {f.sporuri.map((s) =>
              deschis === s.id ? (
                <TableRow key={s.id} className="hover:bg-transparent">
                  <TableCell colSpan={5} className="whitespace-normal">
                    <FormularSpor f={f} nom={nom} acordat={s} gata={() => setDeschis(null)} />
                  </TableCell>
                </TableRow>
              ) : (
                <TableRow key={s.id}>
                  <TableCell>{s.spor}</TableCell>
                  <TableCell className="cifre text-right">{s.valoare ? `${formatLei(s.valoare)} lei` : 'după procent'}</TableCell>
                  <TableCell className="cifre">{formatData(s.deLa) || 'de la angajare'}</TableCell>
                  <TableCell className="cifre">{formatData(s.panaLa) || 'fără sfârșit'}</TableCell>
                  {poateModifica && (
                    <TableCell className="text-right">
                      <Button variant="outline" size="sm" disabled={deschis !== null} onClick={() => setDeschis(s.id)}>
                        Modifică
                      </Button>
                    </TableCell>
                  )}
                </TableRow>
              ),
            )}
          </TableBody>
        </Table>
      )}

      {deschis === 'nou' ? (
        <div className="border-t pt-4">
          <h3 className="mb-3 font-medium">Acordă un spor</h3>
          <FormularSpor f={f} nom={nom} gata={() => setDeschis(null)} />
        </div>
      ) : (
        poateModifica && (
          <Button variant="outline" className="h-9" disabled={deschis !== null} onClick={() => setDeschis('nou')}>
            <Plus />
            Acordă un spor
          </Button>
        )
      )}
    </section>
  )
}

function FormularSpor({ f, nom, acordat, gata }: { f: FisaAngajat; nom?: Nomenclatoare; acordat?: SporAcordat; gata: () => void }) {
  const form = useForm<Valori>({
    defaultValues: {
      sporId: acordat ? String(acordat.sporId) : '',
      valoare: acordat?.valoare ? String(acordat.valoare).replace('.', ',') : '',
      deLa: acordat?.deLa ?? '',
      panaLa: acordat?.panaLa ?? '',
    },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) => {
      const corp = { sporId: acordat ? acordat.sporId : Number(v.sporId) || 0, valoare: numar(v.valoare) ?? 0, deLa: v.deLa || null, panaLa: v.panaLa || null }
      return acordat
        ? api.put(`/api/spital/angajati/${f.marca}/sporuri/${acordat.id}`, corp)
        : api.post(`/api/spital/angajati/${f.marca}/sporuri`, corp)
    },
    { deReincarcat: cheiAngajat(f.marca), confirmare: acordat ? 'Sporul a fost modificat.' : 'Sporul a fost acordat.', dupa: gata },
  )
  const e = form.formState.errors
  const disponibile = nom?.sporuri.filter((s) => s.fel !== 'DinProgramulVechi' || s.id === acordat?.sporId) ?? []
  const sporAles = useWatch({ control: form.control, name: 'sporId' })
  const ales = nom?.sporuri.find((s) => (acordat ? s.id === acordat.sporId : String(s.id) === sporAles))
  const cuSuma = ales?.modCalcul === 'SumaFixa'

  if (nom && disponibile.length === 0) {
    return (
      <div className="space-y-3">
        <p className="text-sm">
          Lista de sporuri a spitalului e goală. Adăugați întâi sporurile în nomenclator (denumirea, procentul sau suma),
          apoi le puteți acorda angajaților.
        </p>
        <Button variant="outline" className="h-9" onClick={gata}>Închide</Button>
      </div>
    )
  }

  return (
    <form ref={primulCamp} className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp
          id="sporId"
          eticheta="Sporul"
          eroare={e.sporId?.message}
          explicatie={ales && !cuSuma && ales.procent ? `${String(ales.procent).replace('.', ',')}% din salariu.` : undefined}
          lat
        >
          <Alegere
            id="sporId"
            aria-invalid={!!e.sporId}
            disabled={!!acordat}
            {...form.register('sporId', {
              onChange: (ev) => {
                const s = nom?.sporuri.find((x) => String(x.id) === ev.target.value)
                if (s?.modCalcul === 'SumaFixa' && s.valoareImplicita) form.setValue('valoare', String(s.valoareImplicita).replace('.', ','))
              },
            })}
          >
            <option value="">Alegeți sporul</option>
            {disponibile.map((s) => <option key={s.id} value={s.id}>{s.denumire}</option>)}
          </Alegere>
        </Camp>
        {cuSuma && (
          <Camp id="valoare" eticheta="Suma lunară (lei)" eroare={e.valoare?.message}>
            <Input id="valoare" className="cifre h-9" inputMode="decimal" aria-invalid={!!e.valoare} {...form.register('valoare', { validate: esteNumar })} />
          </Camp>
        )}
        <Camp id="deLa" eticheta="De la" eroare={e.deLa?.message} explicatie="Gol: de la angajare (sau de la luna de lucru).">
          <InputData id="deLa" className="h-9" aria-invalid={!!e.deLa} {...form.register('deLa', { validate: esteData })} />
        </Camp>
        <Camp id="panaLa" eticheta="Până la" eroare={e.panaLa?.message} explicatie={acordat ? 'Pentru a încheia sporul, scrieți ultima zi.' : 'Gol: fără sfârșit.'}>
          <InputData id="panaLa" className="h-9" aria-invalid={!!e.panaLa} {...form.register('panaLa', { validate: esteData })} />
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={acordat ? 'Salvează sporul' : 'Acordă sporul'} />
    </form>
  )
}
