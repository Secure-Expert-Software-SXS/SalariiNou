import { useMutation, useQueryClient } from '@tanstack/react-query'
import { type ReactNode, useState } from 'react'
import { Link } from 'react-router'
import { toast } from 'sonner'
import { Bifa } from '@/components/formular'
import { Alert, AlertDescription } from '@/components/ui/alert'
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
import { Button, buttonVariants } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { useLuna } from '@/lib/angajati'
import { api, EroareApi } from '@/lib/api'
import { type RezultatInchidere, useStatDePlata, useVerificareInchidere } from '@/lib/calcul'
import { formatLei, numeLuna } from '@/lib/format'
import { poateScrie, useEu } from '@/lib/sesiune'

/** Problemele de închidere care se rezolvă din ecranul de calcul (luna necalculată, date schimbate, necalculați). */
function seRezolvaLaCalcul(p: string) {
  return p.includes('nu a fost calculată') || p.startsWith('Datele s-au schimbat') || p.startsWith('Necalculat')
}

/**
 * Închiderea lunii de lucru: ce o oprește, ce trebuie confirmat și închiderea propriu-zisă. După închidere luna nu
 * se mai modifică (și nu se redeschide), vechimea crește cu o lună și se deschide luna următoare.
 */
export function Inchidere() {
  const luna = useLuna()
  const pornita = luna.data?.pornita === true
  const verificare = useVerificareInchidere(pornita)
  const stat = useStatDePlata(pornita ? luna.data?.lunaDeLucru : undefined)
  const scrie = poateScrie(useEu().data)
  const [confirmProbleme, setConfirmProbleme] = useState(false)
  const [intrebare, setIntrebare] = useState(false)
  const [rezultat, setRezultat] = useState<RezultatInchidere | null>(null)

  const qc = useQueryClient()
  const inchidere = useMutation({
    mutationFn: () => api.post<RezultatInchidere>('/api/spital/luna/inchidere', { confirmCuProbleme: confirmProbleme }),
    onSuccess: async (r) => {
      setRezultat(r)
      setIntrebare(false)
      // Se schimbă luna de lucru: tot ce e în memorie ține de luna veche.
      await qc.invalidateQueries()
      toast.success(`Luna ${numeLuna(r.lunaInchisa)} a fost închisă.`)
    },
    onError: () => setIntrebare(false),
  })

  if (rezultat) {
    return (
      <Ecran>
        <div className="max-w-2xl space-y-4">
          <p className="text-lg">
            Luna {numeLuna(rezultat.lunaInchisa)} a fost închisă.
          </p>
          <ul className="list-disc space-y-1 pl-5 text-muted-foreground">
            <li>Luna de lucru este acum {numeLuna(rezultat.lunaNoua)}.</li>
            <li>Vechimea a crescut cu o lună la {rezultat.contracte === 1 ? 'un contract' : `${rezultat.contracte} contracte`}.</li>
            {rezultat.cuProbleme.length > 0 && (
              <li>
                Închisă cu {rezultat.cuProbleme.length === 1 ? 'o problemă confirmată' : `${rezultat.cuProbleme.length} probleme confirmate`};
                rămân scrise în jurnalul de modificări.
              </li>
            )}
          </ul>
          <Link to="/luna" className={buttonVariants({ className: 'h-9' })}>Deschide luna de lucru</Link>
        </div>
      </Ecran>
    )
  }

  const eroare = luna.error ?? verificare.error
  if (eroare) {
    return (
      <Ecran>
        <p className="text-destructive">{eroare.message}</p>
        <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
      </Ecran>
    )
  }
  if (!luna.data || (pornita && !verificare.data)) {
    return (
      <Ecran>
        <div className="space-y-4" aria-busy="true" aria-label="Se încarcă">
          <Skeleton className="h-24 max-w-2xl" />
          <Skeleton className="h-40 max-w-2xl" />
        </div>
      </Ecran>
    )
  }
  if (!pornita) {
    return (
      <Ecran>
        <p className="text-muted-foreground">Nu există o lună de lucru pornită de închis.</p>
        <Link to="/luna" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Luna de lucru</Link>
      </Ecran>
    )
  }

  const v = verificare.data!
  const nume = numeLuna(v.luna)
  const urmatoare = numeLuna(v.lunaUrmatoare)
  const areProbleme = v.probleme.length > 0
  const poateApasa = v.opriri.length === 0 && (!areProbleme || (v.poateInchideCuProbleme && confirmProbleme))
  const greseli = inchidere.error instanceof EroareApi
    ? (Object.keys(inchidere.error.campuri).length > 0 ? Object.values(inchidere.error.campuri).flat() : [inchidere.error.message])
    : inchidere.error ? ['Luna nu s-a putut închide. Încercați din nou.'] : []

  return (
    <Ecran subtitlu={nume}>
      <section aria-labelledby="ce-face" className="max-w-2xl space-y-2">
        <h2 id="ce-face" className="text-xl">Ce se întâmplă la închidere</h2>
        <ul className="list-disc space-y-1 pl-5">
          <li>Datele și rezultatele din {nume} rămân în program, dar nu se mai pot modifica și nu se mai calculează.</li>
          <li>Vechimea angajaților crește cu o lună (fără zilele de concediu fără plată).</li>
          <li>Se deschide {urmatoare}, cu toți angajații activi, ca lună de lucru.</li>
          <li className="font-medium">O lună închisă nu se mai redeschide.</li>
        </ul>
      </section>

      <section aria-labelledby="verificare" className="max-w-2xl space-y-4 border-t pt-6">
        <h2 id="verificare" className="text-xl">Verificarea înainte de închidere</h2>

        {v.opriri.length > 0 && (
          <div className="space-y-2">
            <p className="font-medium text-destructive">Luna nu se poate închide până nu se rezolvă:</p>
            <ul className="list-disc space-y-1 pl-5">{v.opriri.map((o) => <li key={o}>{o}</li>)}</ul>
          </div>
        )}

        {areProbleme && (
          <div className="space-y-2">
            <p className="font-medium text-destructive">
              {v.poateInchideCuProbleme ? 'De verificat înainte de închidere:' : 'De rezolvat înainte de închidere:'}
            </p>
            <ul className="list-disc space-y-1 pl-5">
              {v.probleme.map((p) => (
                <li key={p}>
                  {p}{' '}
                  {seRezolvaLaCalcul(p) && (
                    <Link to="/calcul" className="font-medium text-primary underline-offset-4 hover:underline">Calculul lunii</Link>
                  )}
                </li>
              ))}
            </ul>
            {v.poateInchideCuProbleme && scrie && (
              <Bifa
                id="confirmProbleme"
                text="Am verificat problemele și închid luna așa."
                checked={confirmProbleme}
                onChange={(e) => setConfirmProbleme(e.target.checked)}
              />
            )}
          </div>
        )}

        {!areProbleme && v.opriri.length === 0 && (
          <p>
            Totul e în regulă: luna e calculată, datele nu s-au schimbat după calcul și se poate închide.
          </p>
        )}

        {stat.data?.dataCalcul && (
          <dl className="grid gap-6 sm:grid-cols-3">
            <Cifra eticheta="Angajați activi" valoare={String(v.angajati)} />
            <Cifra eticheta="Venit brut, total" valoare={`${formatLei(stat.data.total.venitBrut)} lei`} />
            <Cifra eticheta="De plată, total" valoare={`${formatLei(stat.data.total.dePlata)} lei`} />
          </dl>
        )}

        {greseli.length > 0 && (
          <Alert variant="destructive">
            <AlertDescription>
              <ul className="space-y-1">{greseli.map((g) => <li key={g}>{g}</li>)}</ul>
            </AlertDescription>
          </Alert>
        )}

        <div className="flex flex-wrap items-center gap-3 border-t pt-4">
          {scrie ? (
            <>
              <Button className="h-10 px-5" disabled={!poateApasa || inchidere.isPending} onClick={() => setIntrebare(true)}>
                Închide luna {nume}
              </Button>
              {!poateApasa && (
                <span className="text-sm text-muted-foreground">
                  {v.opriri.length > 0 || !v.poateInchideCuProbleme ? 'Rezolvați întâi ce e mai sus.' : 'Bifați confirmarea de mai sus.'}
                </span>
              )}
            </>
          ) : (
            <p className="text-sm text-muted-foreground">Luna o închide salarizarea.</p>
          )}
        </div>
      </section>

      <AlertDialog open={intrebare} onOpenChange={(d) => !inchidere.isPending && setIntrebare(d)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Închideți luna {nume}?</AlertDialogTitle>
            <AlertDialogDescription>
              După închidere {nume} nu se mai poate modifica și nu se redeschide. Luna de lucru devine {urmatoare}.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={inchidere.isPending}>Nu închid</AlertDialogCancel>
            <AlertDialogAction disabled={inchidere.isPending} onClick={() => inchidere.mutate()}>
              {inchidere.isPending ? 'Se închide…' : 'Închide luna'}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </Ecran>
  )
}

function Cifra({ eticheta, valoare }: { eticheta: string; valoare: string }) {
  return (
    <div className="space-y-1 border-t pt-3">
      <dt className="text-sm text-muted-foreground">{eticheta}</dt>
      <dd className="cifre font-heading text-2xl">{valoare}</dd>
    </div>
  )
}

function Ecran({ subtitlu, children }: { subtitlu?: string; children: ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl">Închiderea lunii</h1>
        {subtitlu && <p className="text-muted-foreground first-letter:uppercase">{subtitlu}</p>}
      </header>
      {children}
    </div>
  )
}
