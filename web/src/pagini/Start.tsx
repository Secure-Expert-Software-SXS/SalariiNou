import { useQuery } from '@tanstack/react-query'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { api } from '@/lib/api'
import { numeLuna } from '@/lib/format'

interface Rezumat {
  spital: { cod: string; nume: string }
  persoane: number
  contracte: number
  lunaCurenta: string | null
}

/** Pagina de start a unui spital. Aspectul final vine din etapa de stil (Hallmark). */
export function Start() {
  const rezumat = useQuery({ queryKey: ['rezumat'], queryFn: () => api.get<Rezumat>('/api/spital/rezumat') })
  if (rezumat.isPending) return <p className="text-muted-foreground">Se încarcă…</p>
  if (rezumat.isError) return <p className="text-destructive">{rezumat.error.message}</p>
  const r = rezumat.data
  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-semibold">{r.spital.nume}</h1>
      <div className="grid max-w-3xl gap-4 sm:grid-cols-3">
        <Card>
          <CardHeader><CardTitle>Luna de lucru</CardTitle></CardHeader>
          <CardContent className="text-xl">{r.lunaCurenta ? numeLuna(r.lunaCurenta) : 'Nepornită'}</CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle>Persoane</CardTitle></CardHeader>
          <CardContent className="text-xl">{r.persoane}</CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle>Contracte</CardTitle></CardHeader>
          <CardContent className="text-xl">{r.contracte}</CardContent>
        </Card>
      </div>
    </div>
  )
}
