import { TriangleAlertIcon } from 'lucide-react'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { type AvertismentCopii, marimeCopie, textAvertisment, useStareCopii } from '@/lib/copii'
import { formatDataOra } from '@/lib/format'

/** Copiile de siguranță pe pagina super-adminului: ultima copie bună, ultima probă și ce nu e în ordine. */
export function StareCopiiAdministrare() {
  const stare = useStareCopii('/api/admin/copii')
  if (stare.error) return <p className="text-sm text-destructive">Starea copiilor de siguranță nu s-a putut citi: {stare.error.message}</p>
  const s = stare.data
  if (!s) return null
  return (
    <section aria-labelledby="titlu-copii" className="space-y-3">
      <h2 id="titlu-copii" className="text-lg">Copiile de siguranță</h2>
      {!s.configurat ? (
        <p className="text-sm text-muted-foreground">Pe acest server copiile de siguranță nu sunt făcute de program.</p>
      ) : (
        <>
          <dl className="grid gap-x-8 gap-y-1 text-sm sm:grid-cols-[auto_1fr]">
            <dt className="text-muted-foreground">Ultima copie bună</dt>
            <dd className="cifre">
              {s.ultimaCopie ? `${formatDataOra(s.ultimaCopie)}${s.octetiUltimaCopie ? `, ${marimeCopie(s.octetiUltimaCopie)}` : ''}` : 'niciuna'}
            </dd>
            <dt className="text-muted-foreground">Ultima probă de refacere reușită</dt>
            <dd className="cifre">{s.ultimaProba ? formatDataOra(s.ultimaProba) : 'niciuna'}</dd>
          </dl>
          {s.avertismente.length > 0 && <Avertismente stare={s.avertismente} indemn="Verificați serverul (jurnal-copii.txt, în dosarul copiilor)." />}
        </>
      )}
    </section>
  )
}

/** Pe pagina de start a administratorului spitalului: doar dacă ceva nu e în ordine. */
export function AvertismentCopiiSpital() {
  const stare = useStareCopii('/api/spital/copii')
  const s = stare.data
  if (!s?.configurat || s.avertismente.length === 0) return null
  return <Avertismente stare={s.avertismente} indemn="Anunțați persoana care se ocupă de serverul programului." />
}

function Avertismente({ stare, indemn }: { stare: AvertismentCopii[]; indemn: string }) {
  return (
    <Alert variant="destructive" className="max-w-5xl">
      <TriangleAlertIcon />
      <AlertTitle>Copiile de siguranță nu sunt în ordine</AlertTitle>
      <AlertDescription>
        <ul className="space-y-1">
          {stare.map((a) => <li key={a.fel}>{textAvertisment(a)}</li>)}
        </ul>
        <p className="mt-2">{indemn}</p>
      </AlertDescription>
    </Alert>
  )
}

