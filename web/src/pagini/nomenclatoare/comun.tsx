import { Plus } from 'lucide-react'
import { type ReactNode, useId, useState } from 'react'
import type { FieldValues, UseFormReturn } from 'react-hook-form'
import { Button } from '@/components/ui/button'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { api } from '@/lib/api'
import { useTrimitere } from '@/lib/formular'
import { cn } from '@/lib/utils'
import { primulCamp, revino } from '@/lib/tastatura'

export interface Coloana<T> {
  antet: string
  cifre?: boolean
  valoare: (r: T) => ReactNode
}

/**
 * Un nomenclator al spitalului: tabelul, modificarea unui rând pe loc și adăugarea dedesubt. Rândurile nu se șterg
 * (un rând folosit de angajați sau de lunile vechi nu poate dispărea); ce nu se mai folosește se redenumește.
 */
export function ListaNomenclator<T extends { id: number }>({
  randuri,
  coloane,
  gol,
  textAdauga,
  poateModifica,
  formular,
}: {
  randuri: T[]
  coloane: Coloana<T>[]
  gol: string
  textAdauga: string
  poateModifica: boolean
  formular: (rand: T | undefined, gata: () => void) => ReactNode
}) {
  // null = nimic deschis; „nou” = adăugare; un număr = rândul care se modifică.
  const [deschis, setDeschis] = useState<'nou' | number | null>(null)
  const cheie = useId()
  // După salvare sau „Renunță”, cursorul se întoarce pe butonul care a deschis formularul (auditul, U5).
  const inchide = () => {
    if (deschis !== null) revino(`${cheie}-${deschis}`)
    setDeschis(null)
  }

  return (
    <div className="space-y-4">
      {randuri.length === 0 ? (
        <p className="text-sm text-muted-foreground">{gol}</p>
      ) : (
        <Table>
          <TableHeader>
            <TableRow>
              {coloane.map((c) => <TableHead key={c.antet} className={cn('whitespace-normal', c.cifre && 'text-right')}>{c.antet}</TableHead>)}
              {poateModifica && <TableHead><span className="sr-only">Acțiuni</span></TableHead>}
            </TableRow>
          </TableHeader>
          <TableBody>
            {randuri.map((r) =>
              deschis === r.id ? (
                <TableRow key={r.id} className="hover:bg-transparent">
                  <TableCell colSpan={coloane.length + 1} className="whitespace-normal"><div ref={primulCamp}>{formular(r, inchide)}</div></TableCell>
                </TableRow>
              ) : (
                <TableRow key={r.id}>
                  {coloane.map((c) => (
                    <TableCell key={c.antet} className={cn(c.cifre ? 'cifre text-right' : 'whitespace-normal')}>{c.valoare(r)}</TableCell>
                  ))}
                  {poateModifica && (
                    <TableCell className="text-right">
                      <Button variant="outline" size="sm" data-revenire={`${cheie}-${r.id}`} disabled={deschis !== null} onClick={() => setDeschis(r.id)}>Modifică</Button>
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
          <h3 className="mb-3 font-medium">{textAdauga}</h3>
          <div ref={primulCamp}>{formular(undefined, inchide)}</div>
        </div>
      ) : (
        poateModifica && (
          <Button variant="outline" className="h-9" data-revenire={`${cheie}-nou`} disabled={deschis !== null} onClick={() => setDeschis('nou')}>
            <Plus />
            {textAdauga}
          </Button>
        )
      )}
    </div>
  )
}

/** Salvarea unui rând de nomenclator (adăugare sau modificare); după ea se reîncarcă listele din toate ecranele. */
export function useSalvareNomenclator<V extends FieldValues>(
  form: UseFormReturn<V>,
  cale: string,
  id: number | undefined,
  corp: (v: V) => unknown,
  gata: () => void,
  ce: { adaugat: string; modificat: string },
) {
  return useTrimitere(
    form,
    (v) => (id ? api.put(`/api/spital/nomenclatoare/${cale}/${id}`, corp(v)) : api.post(`/api/spital/nomenclatoare/${cale}`, corp(v))),
    { deReincarcat: [['nomenclatoare'], ['angajati'], ['angajat']], confirmare: id ? ce.modificat : ce.adaugat, dupa: gata },
  )
}

export const da = (b: boolean) => (b ? 'Da' : '')
