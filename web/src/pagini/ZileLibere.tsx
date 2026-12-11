import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ChevronLeft, ChevronRight } from 'lucide-react'
import { useState } from 'react'
import { useSearchParams } from 'react-router'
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
import { Skeleton } from '@/components/ui/skeleton'
import { api } from '@/lib/api'
import { useLuna } from '@/lib/angajati'
import { formatData } from '@/lib/format'
import { poateScrie, useEu } from '@/lib/sesiune'
import { cn } from '@/lib/utils'

// Calendarul spitalului: ce zile sunt lucrătoare. Vine cu sărbătorile legale; spitalul schimbă o zi când Guvernul dă
// o zi liberă în plus (sau o zi de recuperare). Zilele lucrătoare hotărăsc salariul pe zi, concediile și pontajul.

interface Zi {
  data: string
  lucratoare: boolean
  /** Cum ar fi după lege (sâmbăta, duminica și sărbătorile legale sunt libere). */
  dupaLege: boolean
  sarbatoare: string | null
  modificabila: boolean
}

interface CalendarAn {
  an: number
  zile: Zi[]
  concedii: number
}

const luni = ['Ianuarie', 'Februarie', 'Martie', 'Aprilie', 'Mai', 'Iunie', 'Iulie', 'August', 'Septembrie', 'Octombrie', 'Noiembrie', 'Decembrie']
const zileSaptamana = ['L', 'Ma', 'Mi', 'J', 'V', 'S', 'D']
const numeZile = ['duminică', 'luni', 'marți', 'miercuri', 'joi', 'vineri', 'sâmbătă']

// Anul de azi, când luna de lucru nu s-a încărcat încă.
const anulAcesta = new Date().getFullYear()

const ziDinSaptamana = (data: string) => new Date(`${data}T12:00:00`).getDay()

export function ZileLibere() {
  const [parametri, setParametri] = useSearchParams()
  const lunaDeLucru = useLuna().data?.lunaDeLucru
  const an = Number(parametri.get('an')) || Number(lunaDeLucru?.slice(0, 4)) || anulAcesta
  const scrie = poateScrie(useEu().data)
  const calendar = useQuery({ queryKey: ['calendar', an], queryFn: () => api.get<CalendarAn>(`/api/spital/calendar?an=${an}`) })
  const [intrebare, setIntrebare] = useState<Zi | null>(null)
  const qc = useQueryClient()

  const schimbare = useMutation({
    mutationFn: (z: Zi) => api.put<CalendarAn>('/api/spital/calendar', { data: z.data, lucratoare: !z.lucratoare }),
    onSuccess: async (r, z) => {
      qc.setQueryData(['calendar', an], r)
      await Promise.all([['pontaj'], ['luna-angajat'], ['stat-de-plata'], ['verificare-luna'], ['inchidere'], ['rezumat']].map((k) => qc.invalidateQueries({ queryKey: k })))
      const concedii = r.concedii === 0 ? '' : r.concedii === 1 ? ' Un concediu are acum alt număr de zile lucrătoare.' : ` ${r.concedii} concedii au acum alt număr de zile lucrătoare.`
      toast.success(`${formatData(z.data)} e acum zi ${z.lucratoare ? 'liberă' : 'lucrătoare'}.${concedii}`)
    },
    onError: (e) => toast.error(e.message),
  })

  const schimbaAn = (a: number) => setParametri({ an: String(a) }, { replace: true })

  return (
    <div className="mx-auto max-w-6xl space-y-5">
      <header className="space-y-1">
        <h1 className="text-3xl">Zile libere</h1>
        <p className="text-muted-foreground">Calendarul spitalului: zilele lucrătoare și cele libere</p>
      </header>

      <p className="max-w-prose text-sm text-muted-foreground">
        Sâmbăta, duminica și sărbătorile legale sunt deja libere. Când Guvernul dă o zi liberă în plus, apăsați pe ziua ei; la
        fel pentru o zi lucrată în loc (o sâmbătă de recuperare). Concediile care cuprind ziua își refac singure zilele
        lucrătoare. Lunile închise nu se mai schimbă.
      </p>

      <div className="flex flex-wrap items-center gap-3">
        <div className="flex items-center gap-1" role="group" aria-label="Anul">
          <Button variant="outline" size="icon" className="size-9" aria-label="Anul dinainte" onClick={() => schimbaAn(an - 1)}>
            <ChevronLeft />
          </Button>
          <span className="cifre w-16 text-center text-lg font-semibold" aria-live="polite">{an}</span>
          <Button variant="outline" size="icon" className="size-9" aria-label="Anul următor" onClick={() => schimbaAn(an + 1)}>
            <ChevronRight />
          </Button>
        </div>
        <ul className="ml-auto flex flex-wrap gap-x-5 gap-y-1 text-sm text-muted-foreground" aria-label="Legenda">
          <li className="flex items-center gap-2"><span className="size-4 rounded-sm border bg-card" />Zi lucrătoare</li>
          <li className="flex items-center gap-2"><span className="size-4 rounded-sm border bg-muted" />Liberă</li>
          <li className="flex items-center gap-2"><span className="size-4 rounded-sm border bg-accent" />Sărbătoare legală</li>
          <li className="flex items-center gap-2"><span className="size-4 rounded-sm border-2 border-primary" />Schimbată de spital</li>
        </ul>
      </div>

      {calendar.isError ? (
        <p className="text-destructive">{calendar.error.message}</p>
      ) : !calendar.data ? (
        <Skeleton className="h-[36rem]" aria-label="Se încarcă calendarul" />
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
          {luni.map((nume, i) => {
            const zile = calendar.data.zile.filter((z) => Number(z.data.slice(5, 7)) === i + 1)
            const lucratoare = zile.filter((z) => z.lucratoare).length
            const goluri = (ziDinSaptamana(zile[0].data) + 6) % 7
            const deLucru = lunaDeLucru?.slice(0, 7) === zile[0].data.slice(0, 7)
            return (
              <section key={nume} aria-label={`${nume} ${an}`} className={cn('rounded-lg border bg-card p-3', deLucru && 'border-primary')}>
                <header className="mb-2 flex items-baseline justify-between gap-2">
                  <h2 className="shrink-0 text-base font-semibold">{nume}</h2>
                  <span className="text-right text-xs text-muted-foreground">
                    <span className="cifre">{lucratoare}</span> zile lucrătoare{deLucru && ', luna de lucru'}
                  </span>
                </header>
                <div className="grid grid-cols-7 gap-0.5 text-center text-xs">
                  {zileSaptamana.map((z) => (
                    <span key={z} className="pb-1 text-muted-foreground" aria-hidden>{z}</span>
                  ))}
                  {Array.from({ length: goluri }, (_, k) => <span key={`g${k}`} />)}
                  {zile.map((z) => {
                    const schimbata = z.lucratoare !== z.dupaLege
                    const descriere = `${numeZile[ziDinSaptamana(z.data)]} ${formatData(z.data)}, ${z.lucratoare ? 'zi lucrătoare' : 'zi liberă'}${z.sarbatoare ? `, ${z.sarbatoare}` : ''}${schimbata ? ', schimbată de spital' : ''}`
                    return (
                      <button
                        key={z.data}
                        type="button"
                        aria-label={descriere}
                        title={descriere}
                        disabled={!scrie || !z.modificabila || schimbare.isPending}
                        onClick={() => setIntrebare(z)}
                        className={cn(
                          'cifre h-8 rounded-sm border border-transparent text-sm transition-colors outline-none focus-visible:ring-3 focus-visible:ring-ring/50 enabled:hover:border-ring disabled:cursor-default',
                          z.lucratoare ? 'bg-card text-foreground' : z.sarbatoare && !schimbata ? 'bg-accent font-semibold text-primary' : 'bg-muted text-muted-foreground',
                          schimbata && 'border-2 border-primary font-semibold',
                          !z.modificabila && 'opacity-60',
                        )}
                      >
                        {Number(z.data.slice(8))}
                      </button>
                    )
                  })}
                </div>
              </section>
            )
          })}
        </div>
      )}

      <AlertDialog open={intrebare !== null} onOpenChange={(d) => !d && setIntrebare(null)}>
        <AlertDialogContent>
          {intrebare && (
            <>
              <AlertDialogHeader>
                <AlertDialogTitle>
                  Faceți {numeZile[ziDinSaptamana(intrebare.data)]}, {formatData(intrebare.data)}, zi {intrebare.lucratoare ? 'liberă' : 'lucrătoare'}?
                </AlertDialogTitle>
                <AlertDialogDescription>
                  {intrebare.sarbatoare && `Este ${intrebare.sarbatoare}, sărbătoare legală. `}
                  Concediile și certificatele medicale care cuprind ziua își refac zilele lucrătoare, iar luna trebuie calculată din
                  nou. Schimbarea rămâne în jurnalul modificărilor și se poate face înapoi oricând, cât luna e deschisă.
                </AlertDialogDescription>
              </AlertDialogHeader>
              <AlertDialogFooter>
                <AlertDialogCancel>Nu schimb</AlertDialogCancel>
                <AlertDialogAction onClick={() => { schimbare.mutate(intrebare); setIntrebare(null) }}>
                  Fă ziua {intrebare.lucratoare ? 'liberă' : 'lucrătoare'}
                </AlertDialogAction>
              </AlertDialogFooter>
            </>
          )}
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
