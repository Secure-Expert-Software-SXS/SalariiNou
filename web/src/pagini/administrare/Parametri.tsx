import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Fragment, useState } from 'react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { Alegere, ButoaneFormular, Camp, ProblemeFormular } from '@/components/formular'
import { SchimbariParametri } from '@/components/SchimbariParametri'
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { api } from '@/lib/api'
import { formatData, formatDataOra, numeLuna } from '@/lib/format'
import { esteNumar, numar, useTrimitere } from '@/lib/formular'
import {
  cheieParametriCentrali,
  trimiteLaSpitale,
  useParametriCentrali,
  verificaTrimiterea,
  type ParametruCentral,
  type Trimitere,
} from '@/lib/parametriCentrali'
import { textParametru } from '@/lib/setari'
import { textPerioada } from '@/pagini/setari/Istoric'

const DIN_ADMINISTRARE = 'adăugată aici'

/**
 * Parametrii legali pentru toate spitalele (super-admin). Vin odată cu programul; când legea se schimbă înainte de o
 * versiune nouă, valoarea nouă se adaugă aici, se verifică ce schimbă în fiecare spital și se trimite la toate.
 */
export function Parametri() {
  const p = useParametriCentrali()
  const [deschis, setDeschis] = useState<string | null>(null)

  return (
    <div className="mx-auto max-w-6xl space-y-8">
      <header className="space-y-1">
        <h1 className="text-3xl">Parametri legali</h1>
        <p className="max-w-prose text-muted-foreground">
          Valorile legale ale tuturor spitalelor. Vin odată cu programul. Când legea se schimbă înainte de o versiune nouă,
          adăugați aici valoarea nouă, apoi trimiteți-o la spitale.
        </p>
      </header>

      {p.error ? (
        <p className="text-destructive">{p.error.message}</p>
      ) : !p.data ? (
        <Skeleton className="h-64" aria-busy="true" aria-label="Se încarcă" />
      ) : (
        <>
          <TrimitereSpitale ultima={p.data.ultimaTrimitere} trimisDe={p.data.trimisDe} />

          {p.data.grupe.map((g) => (
            <section key={g.titlu} aria-labelledby={`grupa-${g.titlu}`} className="space-y-2">
              <h2 id={`grupa-${g.titlu}`} className="text-lg">{g.titlu}</h2>
              <Table className="table-fixed">
                <TableHeader>
                  <TableRow>
                    <TableHead className="w-[36%] whitespace-normal">Parametrul</TableHead>
                    <TableHead className="w-[20%] whitespace-normal">În {numeLuna(p.data.luna)}</TableHead>
                    <TableHead className="whitespace-normal">Valabil</TableHead>
                    <TableHead className="w-32"><span className="sr-only">Valoare nouă</span></TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {g.parametri.map((x) => (
                    <Fragment key={x.cod}>
                      <TableRow className="align-top">
                        <TableCell className="whitespace-normal">{x.denumire}</TableCell>
                        <TableCell className="cifre whitespace-normal font-medium">
                          {x.valoare === null ? <span className="font-normal text-muted-foreground">Nu se aplică</span> : textParametru(x.valoare, x.unitate)}
                        </TableCell>
                        <TableCell className="cifre whitespace-normal text-muted-foreground">
                          <Valabil x={x} luna={p.data.luna} />
                        </TableCell>
                        <TableCell className="text-right">
                          <Button variant="outline" size="sm" disabled={deschis !== null} onClick={() => setDeschis(x.cod)}
                            aria-label={`Valoare nouă: ${x.denumire}`}>
                            Valoare nouă
                          </Button>
                        </TableCell>
                      </TableRow>
                      {deschis === x.cod && (
                        <TableRow className="hover:bg-transparent">
                          <TableCell colSpan={4} className="whitespace-normal bg-muted/40 py-4">
                            <FormularValoare x={x} luna={p.data.luna} inceput={p.data.inceputSablon} gata={() => setDeschis(null)} />
                          </TableCell>
                        </TableRow>
                      )}
                    </Fragment>
                  ))}
                </TableBody>
              </Table>
            </section>
          ))}
          <p className="max-w-prose text-sm text-muted-foreground">
            Grila de impozit și procentele concediului medical se schimbă doar cu o versiune nouă a programului; se trimit și
            ele la spitale, odată cu valorile de mai sus.
          </p>
        </>
      )}
    </div>
  )
}

/** Perioada valorii de acum și valorile stabilite pentru lunile următoare. */
function Valabil({ x, luna }: { x: ParametruCentral; luna: string }) {
  const curent = x.istoric.find((i) => i.valabilDeLa <= luna && (!i.valabilPanaLa || i.valabilPanaLa >= luna))
  const viitoare = x.istoric.filter((i) => i.valabilDeLa > luna).reverse()
  return (
    <>
      {curent && (
        <span className="block">
          {textPerioada(curent.valabilDeLa, curent.valabilPanaLa)}
          {curent.dinAdministrare && `, ${DIN_ADMINISTRARE}`}
        </span>
      )}
      {viitoare.map((i) => (
        <span key={i.valabilDeLa} className="block text-foreground">
          Din {formatData(i.valabilDeLa)}: {textParametru(i.valoare, x.unitate)}
          {i.dinAdministrare && <span className="text-muted-foreground">, {DIN_ADMINISTRARE}</span>}
        </span>
      ))}
    </>
  )
}

/** Verificarea (ce se schimbă în fiecare spital) și trimiterea la toate spitalele. */
function TrimitereSpitale({ ultima, trimisDe }: { ultima: string | null; trimisDe: string | null }) {
  const qc = useQueryClient()
  const [rezultat, setRezultat] = useState<Trimitere | null>(null)
  const [intrebare, setIntrebare] = useState(false)
  const verificare = useMutation({ mutationFn: verificaTrimiterea, onSuccess: setRezultat })
  const trimitere = useMutation({
    mutationFn: trimiteLaSpitale,
    onSuccess: async (r) => {
      setRezultat(r)
      setIntrebare(false)
      await qc.invalidateQueries({ queryKey: cheieParametriCentrali })
      const cu = r.spitale.filter((s) => s.schimbari.length > 0).length
      toast.success(cu === 0 ? 'Toate spitalele erau deja la zi.' : cu === 1 ? 'Valorile au ajuns la un spital.' : `Valorile au ajuns la ${cu} spitale.`)
    },
  })
  const deSchimbat = rezultat?.data === null ? rezultat.spitale.filter((s) => s.schimbari.length > 0).length : 0
  const eroare = verificare.error ?? trimitere.error

  return (
    <section aria-labelledby="trimitere" className="space-y-4 rounded-lg border p-4">
      <div className="space-y-1">
        <h2 id="trimitere" className="text-lg">Trimiterea la spitale</h2>
        <p className="max-w-prose text-sm text-muted-foreground">
          Fiecare spital primește valorile de aici din prima lui lună deschisă; lunile închise nu se schimbă. O valoare pusă
          de spital se înlocuiește, iar o lună deja calculată trebuie calculată din nou. Administratorul spitalului vede ce
          s-a schimbat la Setări, Parametri legali.
        </p>
        <p className="text-sm">
          {ultima ? `Trimiși ultima dată pe ${formatDataOra(ultima)}${trimisDe ? `, de ${trimisDe}` : ''}.` : 'Nu s-au trimis încă de aici.'}
        </p>
      </div>
      <div className="flex flex-wrap gap-2">
        <Button variant="outline" onClick={() => verificare.mutate()} disabled={verificare.isPending || trimitere.isPending}>
          {verificare.isPending ? 'Se verifică…' : 'Verifică ce se schimbă în spitale'}
        </Button>
        {rezultat?.data === null && deSchimbat > 0 && (
          <Button onClick={() => setIntrebare(true)} disabled={trimitere.isPending}>Trimite la toate spitalele</Button>
        )}
      </div>
      {eroare && <p className="text-destructive">{eroare.message}</p>}

      {rezultat && (
        <div className="space-y-4">
          <p className="font-medium">
            {rezultat.data
              ? `Trimis pe ${formatDataOra(rezultat.data)}.`
              : deSchimbat === 0
                ? 'Toate spitalele au deja aceste valori.'
                : deSchimbat === 1
                  ? 'Se schimbă ceva într-un spital.'
                  : `Se schimbă ceva în ${deSchimbat} spitale.`}
          </p>
          {rezultat.spitale.map((s) => (
            <div key={s.cod} className="space-y-1">
              <h3 className="font-medium">{s.nume}</h3>
              {s.observatie ? (
                <p className="text-sm text-muted-foreground">{s.observatie}</p>
              ) : s.schimbari.length === 0 ? (
                <p className="text-sm text-muted-foreground">La zi: nu se schimbă nimic.</p>
              ) : (
                <>
                  <p className="text-sm text-muted-foreground">
                    {s.dinLuna ? `Din ${numeLuna(s.dinLuna)}, prima lună deschisă.` : 'Spitalul nu are luni închise.'}
                  </p>
                  <SchimbariParametri schimbari={s.schimbari} eticheta={`Ce se schimbă: ${s.nume}`} />
                </>
              )}
            </div>
          ))}
        </div>
      )}

      <AlertDialog open={intrebare} onOpenChange={(d) => !trimitere.isPending && setIntrebare(d)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Trimiteți valorile la spitale?</AlertDialogTitle>
            <AlertDialogDescription>
              {deSchimbat === 1 ? 'Un spital primește' : `${deSchimbat} spitale primesc`} valorile verificate, în lunile deschise.
              Lunile deja calculate vor trebui calculate din nou.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={trimitere.isPending}>Nu trimit</AlertDialogCancel>
            <AlertDialogAction disabled={trimitere.isPending} onClick={() => trimitere.mutate()}>
              {trimitere.isPending ? 'Se trimite…' : 'Trimite'}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  )
}

/** Lunile din care se poate aplica o valoare nouă: de la începutul șablonului (cel mult un an în urmă) până peste doi ani. */
function luni(luna: string, inceput: string): string[] {
  const [an, l] = luna.split('-').map(Number)
  return Array.from({ length: 37 }, (_, i) => {
    const d = new Date(an, l - 13 + i, 1)
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-01`
  }).filter((x) => x >= inceput)
}

interface ValoriFormular {
  valoare: string
  dinLuna: string
}

/** Valoarea nouă a unui parametru, pentru toate spitalele, din luna aleasă. */
function FormularValoare({ x, luna, inceput, gata }: { x: ParametruCentral; luna: string; inceput: string; gata: () => void }) {
  const daNu = x.unitate === 'da/nu'
  const form = useForm<ValoriFormular>({ defaultValues: { valoare: daNu ? String(x.valoare ?? 0) : '', dinLuna: luna } })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) =>
      api.post(`/api/admin/parametri/${x.cod}`, {
        // Virgula e mereu separatorul zecimal la server („2,125” nu se citește ca mii).
        valoare: daNu ? v.valoare : String(numar(v.valoare)).replace('.', ','),
        dinLuna: v.dinLuna,
      }),
    { deReincarcat: [cheieParametriCentrali], confirmare: 'Valoarea nouă a fost salvată. Trimiteți-o la spitale când sunteți gata.', dupa: gata },
  )
  const e = form.formState.errors

  return (
    <form className="space-y-3" onSubmit={trimite} noValidate aria-label={`Valoare nouă: ${x.denumire}`}>
      <p className="max-w-prose text-sm text-muted-foreground">
        Valoarea ține până la următoarea schimbare deja stabilită. Ajunge în spitale doar după „Trimite la toate spitalele”.
        La versiunea următoare a programului intră și în valorile lui.
      </p>
      <ProblemeFormular probleme={probleme} />
      <div className="grid max-w-xl gap-4 sm:grid-cols-2">
        <Camp id="valoare" eticheta={daNu ? x.denumire : `Valoarea nouă (${x.unitate})`} eroare={e.valoare?.message}>
          {daNu ? (
            <Alegere id="valoare" autoFocus {...form.register('valoare')}>
              <option value="1">Da</option>
              <option value="0">Nu</option>
            </Alegere>
          ) : (
            <Input id="valoare" className="cifre h-9" inputMode="decimal" autoFocus aria-invalid={!!e.valoare}
              {...form.register('valoare', { required: 'Scrieți valoarea nouă.', validate: esteNumar })} />
          )}
        </Camp>
        <Camp id="dinLuna" eticheta="Se aplică din luna" eroare={e.dinLuna?.message}>
          <Alegere id="dinLuna" aria-invalid={!!e.dinLuna} {...form.register('dinLuna')}>
            {luni(luna, inceput).map((l) => <option key={l} value={l}>{numeLuna(l)}</option>)}
          </Alegere>
        </Camp>
      </div>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} />
    </form>
  )
}
