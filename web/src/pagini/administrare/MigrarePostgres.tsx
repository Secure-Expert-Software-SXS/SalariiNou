import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { toast } from 'sonner'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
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
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { formatDataOra } from '@/lib/format'
import { cheieMigrarePostgres, migreaza, useMigrarePostgres } from '@/lib/migrarePostgres'

/**
 * „Migrare Postgre” (super-admin): copiază toate datele programului de pe serverul principal (Supabase) pe serverul
 * PostgreSQL de rezervă, unu la unu. Pe Supabase nu se schimbă nimic; pe PostgreSQL, bazele se înlocuiesc.
 */
export function MigrarePostgres() {
  const stare = useMigrarePostgres()
  const client = useQueryClient()
  const [confirmare, setConfirmare] = useState(false)
  const migrare = useMutation({
    mutationFn: migreaza,
    onSuccess: () => toast.success('Datele au fost copiate pe PostgreSQL și verificate.'),
    onSettled: () => client.invalidateQueries({ queryKey: cheieMigrarePostgres }),
  })

  const s = stare.data
  const poate = !!s && s.configurata && !s.problema && s.baze.length > 0
  return (
    <div className="mx-auto max-w-4xl space-y-8">
      <header className="space-y-1">
        <h1 className="text-3xl">Migrare Postgre</h1>
        <p className="max-w-prose text-muted-foreground">
          Copiază toate datele programului (spitalele, conturile și datele fiecărui spital) de pe serverul principal, Supabase,
          pe serverul PostgreSQL de rezervă. Pe Supabase nu se schimbă nimic. Pe PostgreSQL, datele de acolo se înlocuiesc cu
          cele de acum.
        </p>
      </header>

      {stare.error ? (
        <p className="text-destructive">{stare.error.message}</p>
      ) : !s ? (
        <Skeleton className="h-48" aria-busy="true" aria-label="Se încarcă" />
      ) : (
        <>
          {s.problema && (
            <Alert variant="destructive">
              <AlertTitle>Migrarea nu se poate face acum</AlertTitle>
              <AlertDescription>{s.problema}</AlertDescription>
            </Alert>
          )}
          {s.server && (
            <p>
              Serverul PostgreSQL: <span className="font-medium">{s.server}</span>
            </p>
          )}
          {s.baze.length > 0 && (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Ce se copiază</TableHead>
                  <TableHead>Baza de date</TableHead>
                  <TableHead>Pe PostgreSQL acum</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {s.baze.map((b) => (
                  <TableRow key={b.baza}>
                    <TableCell>{b.spital ? `Spitalul „${b.spital}”` : 'Lista spitalelor și conturile'}</TableCell>
                    <TableCell>{b.baza}</TableCell>
                    <TableCell>{b.existaPePostgres ? 'există, se înlocuiește' : 'nu există, se face'}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
          {s.ultima && (
            <p className="text-muted-foreground">
              Ultima migrare: {formatDataOra(s.ultima.data)},{' '}
              {s.ultima.reusita ? 'reușită' : `nereușită (${s.ultima.mesaj ?? 'fără motiv'})`}.
            </p>
          )}
          <div className="flex items-center gap-3">
            <Button disabled={!poate || migrare.isPending} onClick={() => setConfirmare(true)}>
              {migrare.isPending ? 'Se copiază datele…' : 'Migrare Postgre'}
            </Button>
            {migrare.isPending && <span className="text-muted-foreground">Durează cam un minut sau două. Nu închideți pagina.</span>}
          </div>
          {migrare.error && <p className="text-destructive">{migrare.error.message}</p>}
          {migrare.data && (
            <div className="space-y-1">
              <p className="font-medium">Copiate și verificate, tabel cu tabel:</p>
              <ul className="list-disc pl-6">
                {migrare.data.linii.map((l) => (
                  <li key={l}>{l}</li>
                ))}
              </ul>
            </div>
          )}
        </>
      )}

      <AlertDialog open={confirmare} onOpenChange={setConfirmare}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Copiați datele pe PostgreSQL?</AlertDialogTitle>
            <AlertDialogDescription>
              Tot ce e acum pe serverul PostgreSQL de rezervă se înlocuiește cu datele de pe Supabase. Pe Supabase nu se schimbă
              nimic.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Renunț</AlertDialogCancel>
            <AlertDialogAction
              onClick={() => {
                setConfirmare(false)
                migrare.mutate()
              }}
            >
              Copiază pe PostgreSQL
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
