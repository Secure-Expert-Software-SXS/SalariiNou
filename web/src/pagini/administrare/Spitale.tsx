import { Plus } from 'lucide-react'
import { Link } from 'react-router'
import { AvertismentCertificat, StareCopiiAdministrare } from '@/components/StareCopii'
import { buttonVariants } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { textStareSpital, useSpitale } from '@/lib/administrare'
import { formatNumar, numeLuna } from '@/lib/format'
import { cn } from '@/lib/utils'

/** Lista spitalelor (super-admin), cu starea fiecăruia, și intrarea în punerea în funcțiune a unui spital nou. */
export function Spitale() {
  const spitale = useSpitale()

  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header className="flex flex-wrap items-end justify-between gap-4">
        <div className="space-y-1">
          <h1 className="text-3xl">Spitale</h1>
          <p className="max-w-prose text-muted-foreground">
            Spitalele care folosesc programul. Fiecare are datele, setările și conturile lui, separate de ale celorlalte.
          </p>
        </div>
        <Link to="/administrare/spital-nou" className={cn(buttonVariants(), 'h-9')}>
          <Plus />
          Spital nou
        </Link>
      </header>

      {spitale.error ? (
        <p className="text-destructive">{spitale.error.message}</p>
      ) : !spitale.data ? (
        <Skeleton className="h-64" aria-busy="true" aria-label="Se încarcă" />
      ) : spitale.data.length === 0 ? (
        <p className="text-muted-foreground">Nu există încă niciun spital. Începeți cu „Spital nou”.</p>
      ) : (
        <Table aria-label="Spitalele">
          <TableHeader>
            <TableRow>
              <TableHead>Spitalul</TableHead>
              <TableHead>CUI</TableHead>
              <TableHead className="text-right">Angajați</TableHead>
              <TableHead>Luna de lucru</TableHead>
              <TableHead>Ultima lună închisă</TableHead>
              <TableHead className="text-right">Conturi</TableHead>
              <TableHead className="whitespace-normal">Starea</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {spitale.data.map((s) => (
              <TableRow key={s.cod} className={cn(!s.activ && 'text-muted-foreground')}>
                <TableCell className="whitespace-normal">
                  <Link to={`/administrare/spitale/${s.cod}`} className="font-medium text-primary underline-offset-4 hover:underline focus-visible:underline">
                    {s.nume}
                  </Link>
                </TableCell>
                <TableCell className="cifre">{s.cui}</TableCell>
                <TableCell className="cifre text-right">{formatNumar(s.angajati)}</TableCell>
                <TableCell>{s.lunaDeLucru ? numeLuna(s.lunaDeLucru) : ''}</TableCell>
                <TableCell>{s.ultimaLunaInchisa ? numeLuna(s.ultimaLunaInchisa) : ''}</TableCell>
                <TableCell className="cifre text-right">{s.conturi}</TableCell>
                <TableCell className={cn('whitespace-normal', (s.problemaBaza || s.problemaCheie) && 'text-destructive')}>{textStareSpital(s)}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      )}

      <AvertismentCertificat adresa="/api/admin/certificat" indemn="Pașii de înlocuire sunt în ghidul pentru IT (CITESTE.md, „Certificatul https”)." />
      <StareCopiiAdministrare />
    </div>
  )
}
