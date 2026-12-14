import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { toast } from 'sonner'
import {
  AlertDialog,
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
import { cheiCalcul } from '@/lib/calcul'
import { formatData } from '@/lib/format'

// Trecerea la o tranșă nouă de vechime: gradația (sau gradul, la conducere) din grila de vechime, pusă de la 1 ale lunii de
// lucru pentru cei aleși. Specialistul a cerut ca programul să nu schimbe singur sumele, deci omul vede lista și confirmă;
// salariul funcției la noua gradație se pune doar dacă bifează separat.

interface RandGradatie {
  marca: number
  nume: string
  aniVechime: number
  treaptaActuala: string
  treaptaNoua: string
}

interface GradatiiDePus {
  deLa: string
  randuri: RandGradatie[]
}

interface Rezultat {
  deLa: string
  modificati: number
  salariiSchimbate: number
  faraSalariu: string[]
}

/** Butonul din lista de probleme „Angajați cu grad / gradație eronată” și fereastra lui. */
export function GradatiiNoi() {
  const [deschis, setDeschis] = useState(false)
  return (
    <>
      <Button variant="outline" size="sm" onClick={() => setDeschis(true)}>Pune gradația nouă…</Button>
      {deschis && <Fereastra onInchide={() => setDeschis(false)} />}
    </>
  )
}

function Fereastra({ onInchide }: { onInchide: () => void }) {
  const lista = useQuery({ queryKey: ['gradatii-noi'], queryFn: () => api.get<GradatiiDePus>('/api/spital/luna/gradatii') })
  const [alesi, setAlesi] = useState<Set<number> | null>(null)
  const [cuSalariu, setCuSalariu] = useState(false)
  const qc = useQueryClient()
  const randuri = lista.data?.randuri ?? []
  const bifati = alesi ?? new Set(randuri.map((r) => r.marca))

  const pune = useMutation({
    mutationFn: () => api.post<Rezultat>('/api/spital/luna/gradatii', { marci: [...bifati], cuSalariulFunctiei: cuSalariu }),
    onSuccess: async (r) => {
      await Promise.all([...cheiCalcul, ['gradatii-noi'], ['angajat']].map((k) => qc.invalidateQueries({ queryKey: k })))
      const salarii = cuSalariu ? ` Salariul funcției: ${r.salariiSchimbate === 1 ? 'un angajat' : `${r.salariiSchimbate} angajați`}.` : ''
      toast.success(`Gradația nouă e pusă de la ${formatData(r.deLa)} la ${r.modificati === 1 ? 'un angajat' : `${r.modificati} angajați`}.${salarii} Calculați luna din nou.`)
      if (r.faraSalariu.length > 0) {
        toast.warning(`Salariul a rămas neschimbat la: ${r.faraSalariu.join(' ')}`, { duration: 20000 })
      }
      onInchide()
    },
    onError: (e) => toast.error(e instanceof EroareApi
      ? [...Object.values(e.campuri).flat()].join(' ') || e.message
      : 'Gradațiile nu s-au putut pune. Încercați din nou.', { duration: 15000 }),
  })

  function comuta(marca: number, bifat: boolean) {
    const n = new Set(bifati)
    if (bifat) n.add(marca)
    else n.delete(marca)
    setAlesi(n)
  }

  return (
    <AlertDialog open onOpenChange={(o) => !o && onInchide()}>
      <AlertDialogContent className="data-[size=default]:max-w-[calc(100%-2rem)] data-[size=default]:sm:max-w-2xl">
        <AlertDialogHeader>
          <AlertDialogTitle>Gradația nouă după vechime</AlertDialogTitle>
          <AlertDialogDescription>
            {lista.data
              ? `Pentru cei bifați se pune gradația din grila de vechime, de la ${formatData(lista.data.deLa)}. Restul încadrării rămâne la fel.`
              : 'Se caută angajații trecuți într-o tranșă nouă de vechime…'}
          </AlertDialogDescription>
        </AlertDialogHeader>
        {lista.error ? (
          <p className="text-destructive">{lista.error.message}</p>
        ) : lista.data && randuri.length === 0 ? (
          <p className="text-muted-foreground">Toți au gradația potrivită vechimii. Calculați luna din nou.</p>
        ) : lista.data ? (
          <div className="space-y-3">
            <div className="max-h-80 overflow-auto rounded-lg border">
              <Table>
                <TableHeader>
                  <TableRow className="hover:bg-transparent">
                    <TableHead className="w-10">
                      <input type="checkbox" aria-label="Toți" className="size-4 accent-primary"
                        checked={randuri.every((r) => bifati.has(r.marca))}
                        onChange={(e) => setAlesi(new Set(e.target.checked ? randuri.map((r) => r.marca) : []))} />
                    </TableHead>
                    <TableHead className="w-16 text-right">Marca</TableHead>
                    <TableHead>Numele</TableHead>
                    <TableHead className="text-right">Vechimea</TableHead>
                    <TableHead>Acum</TableHead>
                    <TableHead>Nouă</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {randuri.map((r) => (
                    <TableRow key={r.marca}>
                      <TableCell>
                        <input type="checkbox" aria-label={`Gradația nouă pentru ${r.nume}`} className="size-4 accent-primary"
                          checked={bifati.has(r.marca)} onChange={(e) => comuta(r.marca, e.target.checked)} />
                      </TableCell>
                      <TableCell className="cifre text-right">{r.marca}</TableCell>
                      <TableCell>{r.nume}</TableCell>
                      <TableCell className="cifre text-right">{r.aniVechime === 1 ? '1 an' : `${r.aniVechime} ani`}</TableCell>
                      <TableCell>{r.treaptaActuala}</TableCell>
                      <TableCell className="font-medium">{r.treaptaNoua}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
            <label className="flex items-start gap-2 text-sm">
              <input type="checkbox" className="mt-0.5 size-4 accent-primary" checked={cuSalariu} onChange={(e) => setCuSalariu(e.target.checked)} />
              <span>
                Și salariul funcției la noua gradație, din Nomenclatoare, Funcții (doar unde e mai mare decât salariul de acum).
                Nebifat, salariul nu se schimbă.
              </span>
            </label>
          </div>
        ) : null}
        <AlertDialogFooter>
          <AlertDialogCancel>Renunț</AlertDialogCancel>
          {randuri.length > 0 && (
            <Button disabled={bifati.size === 0 || pune.isPending} onClick={() => pune.mutate()}>
              {pune.isPending ? 'Se pune…' : bifati.size === 1 ? 'Pune gradația la un angajat' : `Pune gradația la ${bifati.size} angajați`}
            </Button>
          )}
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  )
}
