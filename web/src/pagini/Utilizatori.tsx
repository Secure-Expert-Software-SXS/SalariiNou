import { ConturiSpital } from '@/components/ConturiSpital'

/** Conturile colegilor de la spital (doar pentru administratorul spitalului). */
export function Utilizatori() {
  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl">Utilizatori</h1>
        <p className="max-w-prose text-muted-foreground">
          Conturile colegilor de la acest spital. Un cont nu se șterge: când cineva pleacă, contul i se blochează.
        </p>
      </header>
      <ConturiSpital adresa="/api/spital/utilizatori" />
    </div>
  )
}
