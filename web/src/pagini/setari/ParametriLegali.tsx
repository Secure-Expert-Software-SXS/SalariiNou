import { Fragment, useState } from 'react'
import { useForm } from 'react-hook-form'
import { Alegere, ButoaneFormular, Camp, ProblemeFormular } from '@/components/formular'
import { SchimbariParametri } from '@/components/SchimbariParametri'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { api } from '@/lib/api'
import { cheiCalcul } from '@/lib/calcul'
import { formatData, formatDataOra, formatLei, formatNumar, numeLuna } from '@/lib/format'
import { esteNumar, numar, useTrimitere } from '@/lib/formular'
import { textParametru, type Parametru, type ParametriLegali as DateParametri } from '@/lib/setari'
import { Istoric, textPerioada } from './Istoric'

const DE_SPITAL = 'adăugată de spital'

/** Perioada valorii din luna de lucru și valorile stabilite deja pentru lunile următoare. */
function Valabil({ p, luna }: { p: Parametru; luna: string }) {
  const curent = p.istoric.find((x) => x.valabilDeLa <= luna && (!x.valabilPanaLa || x.valabilPanaLa >= luna))
  const viitoare = p.istoric.filter((x) => x.valabilDeLa > luna).reverse()
  return (
    <>
      {curent && (
        <span className="block">
          {textPerioada(curent.valabilDeLa, curent.valabilPanaLa)}
          {curent.adaugatDeSpital && `, ${DE_SPITAL}`}
        </span>
      )}
      {viitoare.map((x) => (
        <span key={x.valabilDeLa} className="block text-foreground">
          Din {formatData(x.valabilDeLa)}: {textParametru(x.valoare, p.unitate)}
          {x.adaugatDeSpital && <span className="text-muted-foreground">, {DE_SPITAL}</span>}
        </span>
      ))}
    </>
  )
}

/**
 * Parametrii legali din luna de lucru (salariul minim, contribuțiile, deducerea ...). Se actualizează odată cu
 * programul; administratorul spitalului poate adăuga o valoare nouă când legea s-a schimbat și actualizarea nu a sosit.
 */
export function ParametriLegali({ p, poateAdauga }: { p: DateParametri; poateAdauga: boolean }) {
  const luna = numeLuna(p.luna)
  const cotaUnica = p.impozit.length === 1 && p.impozit[0].venitDeLa === 0
  const [deschis, setDeschis] = useState<string | null>(null)
  const actualizare = p.ultimaActualizare
  return (
    <div className="space-y-8">
      {actualizare && (
        <Alert>
          <AlertTitle>Parametrii legali au fost actualizați pe {formatDataOra(actualizare.data)}</AlertTitle>
          <AlertDescription className="space-y-3">
            <p>
              Valorile de mai jos au venit de la administratorul programului, pentru lunile deschise; lunile închise au rămas
              cum erau. O lună deja calculată trebuie calculată din nou înainte de închidere.
            </p>
            <SchimbariParametri schimbari={actualizare.schimbari} eticheta="Ce s-a schimbat la ultima actualizare" />
          </AlertDescription>
        </Alert>
      )}
      {p.grupe.map((g) => (
        <section key={g.titlu} aria-labelledby={`grupa-${g.titlu}`} className="space-y-2">
          <h3 id={`grupa-${g.titlu}`} className="text-lg">{g.titlu}</h3>
          <Table className="table-fixed">
            <TableHeader>
              <TableRow>
                <TableHead className="w-[36%] whitespace-normal">Parametrul</TableHead>
                <TableHead className="w-[20%] whitespace-normal">În {luna}</TableHead>
                <TableHead className="whitespace-normal">Valabil</TableHead>
                {poateAdauga && <TableHead className="w-32"><span className="sr-only">Valoare nouă</span></TableHead>}
              </TableRow>
            </TableHeader>
            <TableBody>
              {g.parametri.map((x) => (
                <Fragment key={x.cod}>
                  <TableRow className="align-top">
                    <TableCell className="whitespace-normal">
                      {x.denumire}
                      <Istoric
                        id={`istoric-${x.cod}`}
                        perioade={x.istoric.map((i) => ({
                          ...i,
                          text: textParametru(i.valoare, x.unitate) + (i.adaugatDeSpital ? ` (${DE_SPITAL})` : ''),
                        }))}
                      />
                    </TableCell>
                    <TableCell className="cifre whitespace-normal font-medium">
                      {x.valoare === null ? <span className="font-normal text-muted-foreground">Nu se aplică</span> : textParametru(x.valoare, x.unitate)}
                    </TableCell>
                    <TableCell className="cifre whitespace-normal text-muted-foreground">
                      <Valabil p={x} luna={p.luna} />
                    </TableCell>
                    {poateAdauga && (
                      <TableCell className="text-right">
                        <Button variant="outline" size="sm" disabled={deschis !== null} onClick={() => setDeschis(x.cod)}
                          aria-label={`Valoare nouă: ${x.denumire}`}>
                          Valoare nouă
                        </Button>
                      </TableCell>
                    )}
                  </TableRow>
                  {deschis === x.cod && (
                    <TableRow className="hover:bg-transparent">
                      <TableCell colSpan={4} className="whitespace-normal bg-muted/40 py-4">
                        <FormularParametru x={x} luna={p.luna} gata={() => setDeschis(null)} />
                      </TableCell>
                    </TableRow>
                  )}
                </Fragment>
              ))}
            </TableBody>
          </Table>
        </section>
      ))}

      <section aria-labelledby="grupa-impozit" className="space-y-2">
        <h3 id="grupa-impozit" className="text-lg">Impozitul pe venit</h3>
        {cotaUnica ? (
          <p>Cota de impozit: <span className="cifre font-medium">{formatNumar(p.impozit[0].procent)}%</span>, pentru orice venit.</p>
        ) : p.impozit.length === 0 ? (
          <p className="text-destructive">Nu există cota de impozit pentru {luna}.</p>
        ) : (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Venitul</TableHead>
                <TableHead className="text-right">Cota</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {p.impozit.map((t) => (
                <TableRow key={t.venitDeLa}>
                  <TableCell className="cifre">de la {formatLei(t.venitDeLa)} lei până la {formatLei(t.venitPanaLa)} lei</TableCell>
                  <TableCell className="cifre text-right">{formatNumar(t.procent)}%</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </section>

      {p.procenteConcediuMedical.length > 0 && (
        <section aria-labelledby="grupa-cm" className="space-y-2">
          <h3 id="grupa-cm" className="text-lg">Procentele indemnizației de concediu medical</h3>
          <p className="max-w-prose text-sm text-muted-foreground">
            După durata concediului (cu certificatele dinainte, la continuare). Pentru celelalte coduri procentul vine din tipul concediului medical.
          </p>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Codul de indemnizație</TableHead>
                <TableHead>Durata concediului</TableHead>
                <TableHead className="text-right">Procentul</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {p.procenteConcediuMedical.map((c) => (
                <TableRow key={`${c.codIndemnizatie}-${c.zileDeLa}`}>
                  <TableCell className="cifre">{c.codIndemnizatie}</TableCell>
                  <TableCell className="cifre">
                    {c.zilePanaLa >= 999 ? `de la ${c.zileDeLa} zile` : `de la ${c.zileDeLa} până la ${c.zilePanaLa} zile`}
                  </TableCell>
                  <TableCell className="cifre text-right">{formatNumar(c.procent)}%</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </section>
      )}
    </div>
  )
}

/** Luna de lucru și următoarele 12, ca „2026-09-01”. */
function luniDeschise(luna: string): string[] {
  const [an, l] = luna.split('-').map(Number)
  return Array.from({ length: 13 }, (_, i) => {
    const d = new Date(an, l - 1 + i, 1)
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-01`
  })
}

interface ValoriParametru {
  valoare: string
  dinLuna: string
}

/** Valoarea nouă a unui parametru legal, dintr-o lună deschisă (doar administratorul spitalului). */
function FormularParametru({ x, luna, gata }: { x: Parametru; luna: string; gata: () => void }) {
  const daNu = x.unitate === 'da/nu'
  const form = useForm<ValoriParametru>({
    defaultValues: { valoare: daNu ? String(x.valoare ?? 0) : '', dinLuna: luna },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) =>
      api.post(`/api/spital/parametri-legali/${x.cod}`, {
        // Virgula e mereu separatorul zecimal la server („2,125” nu se citește ca mii).
        valoare: daNu ? v.valoare : String(numar(v.valoare)).replace('.', ','),
        dinLuna: v.dinLuna,
      }),
    { deReincarcat: [['parametri-legali'], ...cheiCalcul], confirmare: 'Valoarea nouă a fost salvată.', dupa: gata },
  )
  const e = form.formState.errors

  return (
    <form className="space-y-3" onSubmit={trimite} noValidate aria-label={`Valoare nouă: ${x.denumire}`}>
      <p className="max-w-prose text-sm text-muted-foreground">
        Folosiți doar când legea s-a schimbat și actualizarea programului nu a sosit încă. Lunile închise nu se schimbă.
        Când sosește actualizarea programului sau valoarea trimisă de administratorul programului, aceasta o înlocuiește.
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
            {luniDeschise(luna).map((l) => <option key={l} value={l}>{numeLuna(l)}</option>)}
          </Alegere>
        </Camp>
      </div>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} />
    </form>
  )
}
