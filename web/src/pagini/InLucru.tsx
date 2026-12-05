/** Ecran încă nefăcut (etapa 3 îl adaugă). */
export function InLucru({ titlu }: { titlu: string }) {
  return (
    <div className="space-y-2">
      <h1 className="text-2xl font-semibold">{titlu}</h1>
      <p className="text-muted-foreground">Acest ecran urmează.</p>
    </div>
  )
}
