import { useBlocker } from 'react-router'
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
import { areNesalvate } from '@/lib/nesalvat'

/**
 * Întrebarea dinaintea ieșirii dintr-un ecran cu date nesalvate: alt meniu, altă secțiune, alt angajat (orice schimbare a
 * adresei). Una singură pentru toată aplicația (un router are voie la o singură astfel de oprire).
 */
export function GardaNesalvate() {
  const blocare = useBlocker(
    ({ currentLocation, nextLocation }) =>
      areNesalvate() && (currentLocation.pathname !== nextLocation.pathname || currentLocation.search !== nextLocation.search),
  )
  return (
    <AlertDialog open={blocare.state === 'blocked'} onOpenChange={(deschis) => !deschis && blocare.reset?.()}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Plecați fără să salvați?</AlertDialogTitle>
          <AlertDialogDescription>Ați scris date care nu sunt salvate. Dacă plecați, se pierd.</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>Rămân aici</AlertDialogCancel>
          <AlertDialogAction variant="destructive" onClick={() => blocare.proceed?.()}>
            Plec fără să salvez
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  )
}
