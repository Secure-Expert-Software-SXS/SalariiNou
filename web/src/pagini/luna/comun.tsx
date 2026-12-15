import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { type ReactNode, useState } from 'react'
import { toast } from 'sonner'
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
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { api, EroareApi } from '@/lib/api'
import { cheiLuna } from '@/lib/luna'
import { cn } from '@/lib/utils'
import { primulCamp, revino } from '@/lib/tastatura'

export interface Coloana<T> {
  antet: string
  /** Cifrele se aliniază la dreapta. */
  cifre?: boolean
  valoare: (r: T) => ReactNode
}

/**
 * O listă din luna unui angajat (concedii, gărzi, prime, rețineri): tabelul, modificarea unui rând pe loc, adăugarea
 * dedesubt și ștergerea cu confirmare. Formularul îl dă fiecare secțiune.
 */
export function ListaLunii<T extends { id: number; modificabil: boolean }>({
  marca,
  cale,
  randuri,
  coloane,
  gol,
  textAdauga,
  poateModifica,
  formular,
  descriere,
  seModifica = (r) => r.modificabil,
}: {
  marca: number
  /** Partea din adresă: „concedii”, „garzi”, „prime”, „retineri”. */
  cale: string
  randuri: T[]
  coloane: Coloana<T>[]
  gol: string
  textAdauga: string
  poateModifica: boolean
  formular: (rand: T | undefined, gata: () => void) => ReactNode
  /** Ce se șterge, în întrebarea de confirmare (ex. „garda din 12.09.2026”). */
  descriere: (r: T) => string
  /** Rândurile care se pot deschide la „Modifică” (implicit cele din luni deschise; se pot șterge doar acestea). */
  seModifica?: (r: T) => boolean
}) {
  // null = nimic deschis; „nou” = adăugare; un număr = rândul care se modifică.
  const [deschis, setDeschis] = useState<'nou' | number | null>(null)
  // După salvare sau „Renunță”, cursorul se întoarce pe butonul care a deschis formularul (auditul, U5).
  const inchide = () => {
    if (deschis !== null) revino(`${cale}-${deschis}`)
    setDeschis(null)
  }
  const [deSters, setDeSters] = useState<T | null>(null)
  const qc = useQueryClient()
  const stergere = useMutation({
    mutationFn: (r: T) => api.delete(`/api/spital/angajati/${marca}/${cale}/${r.id}`),
    onSuccess: async () => {
      await Promise.all(cheiLuna(marca).map((k) => qc.invalidateQueries({ queryKey: k })))
      toast.success('Rândul a fost șters.')
    },
    onError: (e) => toast.error(e instanceof EroareApi ? e.message : 'Rândul nu s-a putut șterge. Încercați din nou.'),
    onSettled: () => {
      setDeSters(null)
      revino(`${cale}-nou`)
    },
  })
  const actiuni = poateModifica && randuri.some(seModifica)

  return (
    <div className="space-y-4">
      {randuri.length === 0 ? (
        <p className="text-sm text-muted-foreground">{gol}</p>
      ) : (
        <Table>
          <TableHeader>
            <TableRow>
              {coloane.map((c) => (
                <TableHead key={c.antet} className={cn(c.cifre && 'text-right')}>{c.antet}</TableHead>
              ))}
              {actiuni && <TableHead><span className="sr-only">Acțiuni</span></TableHead>}
            </TableRow>
          </TableHeader>
          <TableBody>
            {randuri.map((r) =>
              deschis === r.id ? (
                <TableRow key={r.id} className="hover:bg-transparent">
                  <TableCell colSpan={coloane.length + 1} className="whitespace-normal">
                    <div ref={primulCamp}>{formular(r, inchide)}</div>
                  </TableCell>
                </TableRow>
              ) : (
                <TableRow key={r.id}>
                  {coloane.map((c) => (
                    <TableCell key={c.antet} className={cn(c.cifre && 'cifre text-right')}>{c.valoare(r)}</TableCell>
                  ))}
                  {actiuni && (
                    <TableCell className="text-right">
                      <div className="inline-flex gap-1">
                        {seModifica(r) && (
                          <Button
                            variant="outline"
                            size="sm"
                            data-revenire={`${cale}-${r.id}`}
                            disabled={deschis !== null}
                            onClick={() => setDeschis(r.id)}
                          >
                            Modifică
                          </Button>
                        )}
                        {r.modificabil && (
                          <Button variant="ghost" size="sm" disabled={deschis !== null} onClick={() => setDeSters(r)}>
                            Șterge
                          </Button>
                        )}
                      </div>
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
          <Button variant="outline" className="h-9" data-revenire={`${cale}-nou`} disabled={deschis !== null} onClick={() => setDeschis('nou')}>
            <Plus />
            {textAdauga}
          </Button>
        )
      )}

      <AlertDialog open={deSters !== null} onOpenChange={(d) => !d && !stergere.isPending && setDeSters(null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Ștergeți {deSters ? descriere(deSters) : ''}?</AlertDialogTitle>
            <AlertDialogDescription>
              Rândul dispare din luna angajatului. Ștergerea rămâne scrisă în jurnalul de modificări.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={stergere.isPending}>Nu șterg</AlertDialogCancel>
            <AlertDialogAction variant="destructive" disabled={stergere.isPending} onClick={() => deSters && stergere.mutate(deSters)}>
              {stergere.isPending ? 'Se șterge…' : 'Șterge'}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
