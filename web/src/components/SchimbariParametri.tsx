import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { numeLuna } from '@/lib/format'
import type { SchimbareParametru } from '@/lib/setari'

/** Valorile legale care se schimbă (sau s-au schimbat) la o actualizare centrală: ce, din ce lună, înainte și acum. */
export function SchimbariParametri({ schimbari, eticheta }: { schimbari: SchimbareParametru[]; eticheta: string }) {
  return (
    <Table aria-label={eticheta}>
      <TableHeader>
        <TableRow>
          <TableHead>Parametrul</TableHead>
          <TableHead>Din luna</TableHead>
          <TableHead>Înainte</TableHead>
          <TableHead>Acum</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {schimbari.map((s) => (
          <TableRow key={`${s.ce}-${s.dinLuna}`}>
            <TableCell className="whitespace-normal">{s.ce}</TableCell>
            <TableCell className="cifre">{numeLuna(s.dinLuna)}</TableCell>
            <TableCell className="cifre whitespace-normal text-muted-foreground">{s.inainte}</TableCell>
            <TableCell className="cifre whitespace-normal font-medium">{s.dupa}</TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  )
}
