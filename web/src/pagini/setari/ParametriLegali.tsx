import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { formatLei, formatNumar, numeLuna } from '@/lib/format'
import type { Parametru, ParametriLegali as DateParametri } from '@/lib/setari'
import { Istoric, textPerioada } from './Istoric'

/** Valoarea cu unitatea ei: „4.325 lei”, „25%”, „20% din salariul minim”, „26 ani”. */
function textParametru(n: number, unitate: string) {
  switch (unitate) {
    case 'lei':
      return `${formatLei(n)} lei`
    case '%':
      return `${formatNumar(n)}%`
    case 'da/nu':
      return n ? 'Da' : 'Nu'
    default:
      return unitate.startsWith('%') ? `${formatNumar(n)}${unitate}` : `${formatNumar(n)} ${unitate}`
  }
}

function deLa(p: Parametru, luna: string) {
  const curent = p.istoric.find((x) => x.valabilDeLa <= luna && (!x.valabilPanaLa || x.valabilPanaLa >= luna))
  return curent ? textPerioada(curent.valabilDeLa, curent.valabilPanaLa) : ''
}

/** Parametrii legali din luna de lucru (salariul minim, contribuțiile, deducerea ...), doar de citit. */
export function ParametriLegali({ p }: { p: DateParametri }) {
  const luna = numeLuna(p.luna)
  const cotaUnica = p.impozit.length === 1 && p.impozit[0].venitDeLa === 0
  return (
    <div className="space-y-8">
      {p.grupe.map((g) => (
        <section key={g.titlu} aria-labelledby={`grupa-${g.titlu}`} className="space-y-2">
          <h3 id={`grupa-${g.titlu}`} className="text-lg">{g.titlu}</h3>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead className="w-1/2 whitespace-normal">Parametrul</TableHead>
                <TableHead className="whitespace-normal">În {luna}</TableHead>
                <TableHead className="whitespace-normal">Valabil</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {g.parametri.map((x) => (
                <TableRow key={x.cod} className="align-top">
                  <TableCell className="whitespace-normal">
                    {x.denumire}
                    <Istoric
                      id={`istoric-${x.cod}`}
                      perioade={x.istoric.map((i) => ({ ...i, text: textParametru(i.valoare, x.unitate) }))}
                    />
                  </TableCell>
                  <TableCell className="cifre whitespace-normal font-medium">
                    {x.valoare === null ? <span className="font-normal text-muted-foreground">Nu se aplică</span> : textParametru(x.valoare, x.unitate)}
                  </TableCell>
                  <TableCell className="cifre whitespace-normal text-muted-foreground">{deLa(x, p.luna)}</TableCell>
                </TableRow>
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
