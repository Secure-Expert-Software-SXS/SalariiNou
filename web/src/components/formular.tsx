import { type ComponentProps, type ReactNode, useEffect, useRef } from 'react'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Label } from '@/components/ui/label'
import { cn } from '@/lib/utils'

// Piesele comune ale formularelor de lucru: câmp cu etichetă și greșeală, listă de alegere, bifă și butoanele.
// Trimiterea la API e în `@/lib/formular`.

/** Un câmp: eticheta deasupra, controlul, apoi greșeala (sau o explicație). */
export function Camp({
  id,
  eticheta,
  eroare,
  explicatie,
  lat,
  children,
}: {
  id: string
  eticheta: string
  eroare?: string
  explicatie?: string
  lat?: boolean
  children: ReactNode
}) {
  return (
    <div className={cn('space-y-1.5', lat && 'sm:col-span-2')}>
      <Label htmlFor={id}>{eticheta}</Label>
      {children}
      {eroare ? (
        <p id={`${id}-eroare`} className="text-sm text-destructive">{eroare}</p>
      ) : (
        explicatie && <p className="text-sm text-muted-foreground">{explicatie}</p>
      )}
    </div>
  )
}

/** Listă de alegere, cu aspectul câmpurilor; nativă, ca să meargă din tastatură (litere, săgeți). */
export function Alegere({ className, ...props }: ComponentProps<'select'>) {
  return (
    <select
      className={cn(
        'h-9 w-full min-w-0 rounded-lg border border-input bg-card px-2 text-sm transition-colors outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 aria-invalid:border-destructive aria-invalid:ring-3 aria-invalid:ring-destructive/20 disabled:opacity-50',
        className,
      )}
      {...props}
    />
  )
}

/** Bifă cu textul ei alături. */
export function Bifa({ id, text, ...props }: ComponentProps<'input'> & { id: string; text: string }) {
  return (
    <label htmlFor={id} className="flex min-h-9 cursor-pointer items-center gap-2 text-sm">
      <input
        id={id}
        type="checkbox"
        className="size-4 rounded accent-primary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
        {...props}
      />
      {text}
    </label>
  )
}

/**
 * Grila câmpurilor unui formular. `ingusta`: formularul împarte rândul cu altceva (o listă în stânga, un calcul în
 * dreapta), deci patru câmpuri pe rând încap abia pe un ecran mare; până atunci sunt două.
 */
export function GrilaCampuri({ children, ingusta = false }: { children: ReactNode; ingusta?: boolean }) {
  return <div className={cn('grid gap-x-6 gap-y-4 sm:grid-cols-2', ingusta ? '2xl:grid-cols-4' : 'lg:grid-cols-4')}>{children}</div>
}

/** Problemele care nu țin de un câmp anume (sau de câmpuri care nu sunt pe ecran). */
export function ProblemeFormular({ probleme }: { probleme: string[] }) {
  const loc = useRef<HTMLDivElement>(null)
  const text = probleme.join(' | ')
  // Lista apare sus, iar utilizatorul a apăsat „Salvează” jos: ecranul se mută la ea.
  useEffect(() => {
    if (text) loc.current?.scrollIntoView({ block: 'nearest' })
  }, [text])
  if (probleme.length === 0) return null
  return (
    <Alert ref={loc} variant="destructive">
      <AlertDescription>
        {probleme.length === 1 ? (
          probleme[0]
        ) : (
          <ul className="list-disc space-y-1 pl-4">
            {probleme.map((p) => <li key={p}>{p}</li>)}
          </ul>
        )}
      </AlertDescription>
    </Alert>
  )
}

/** Salvează și Renunță, la capătul formularului. */
export function ButoaneFormular({ seSalveaza, laRenunta, text = 'Salvează' }: { seSalveaza: boolean; laRenunta: () => void; text?: string }) {
  return (
    <div className="flex flex-wrap gap-2 pt-2">
      <Button type="submit" className="h-9" disabled={seSalveaza} title="Ctrl+S">
        {seSalveaza ? 'Se salvează…' : text}
      </Button>
      <Button type="button" variant="outline" className="h-9" onClick={laRenunta} disabled={seSalveaza} data-renunta title="Esc">
        Renunță
      </Button>
    </div>
  )
}
