import { Dialog } from '@base-ui/react/dialog'
import { X } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { scurtaturi } from '@/lib/tastatura'

/** Fereastra cu scurtăturile de tastatură (F1 sau butonul „Scurtături” din bara de sus). */
export function Ajutor({ deschis, schimba }: { deschis: boolean; schimba: (d: boolean) => void }) {
  return (
    <Dialog.Root open={deschis} onOpenChange={schimba}>
      <Dialog.Portal>
        <Dialog.Backdrop className="fixed inset-0 z-50 bg-foreground/20" />
        <Dialog.Popup className="fixed top-1/2 left-1/2 z-50 w-full max-w-lg -translate-x-1/2 -translate-y-1/2 space-y-4 rounded-xl bg-popover p-5 text-popover-foreground ring-1 ring-foreground/10 outline-none">
          <div className="flex items-start justify-between gap-4">
            <div className="space-y-1">
              <Dialog.Title className="font-heading text-lg font-semibold">Lucrul de la tastatură</Dialog.Title>
              <Dialog.Description className="text-sm text-muted-foreground">
                Toate ecranele se pot folosi fără mouse. Lista aceasta se deschide oricând cu F1.
              </Dialog.Description>
            </div>
            <Dialog.Close render={<Button variant="ghost" size="icon" aria-label="Închide" />}>
              <X />
            </Dialog.Close>
          </div>
          <table className="w-full text-sm">
            <tbody>
              {scurtaturi.map((s) => (
                <tr key={s.taste} className="border-b last:border-b-0">
                  <td className="py-1.5 pr-4 align-top whitespace-nowrap">
                    <kbd className="rounded border bg-muted px-1.5 py-0.5 font-sans text-xs font-medium">{s.taste}</kbd>
                  </td>
                  <td className="py-1.5">{s.ce}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </Dialog.Popup>
      </Dialog.Portal>
    </Dialog.Root>
  )
}
