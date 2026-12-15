import * as React from "react"
import { Input as InputPrimitive } from "@base-ui/react/input"
import { cn } from "@/lib/utils"
import { numarRomanesc } from "@/lib/numere"

/**
 * La ieșirea dintr-un câmp cu zecimale (inputMode „decimal”), numărul se rescrie românește dacă putea fi înțeles în
 * două feluri: „2.125” devine „2125,00”, „0.5” devine „0,50”. Omul vede ce a înțeles programul (auditul, U2).
 */
function rescrieNumarul(el: HTMLInputElement) {
  const nou = numarRomanesc(el.value)
  if (nou === null || nou === el.value) return
  // Prin setter-ul nativ și un eveniment „input”: așa află și formularul (react-hook-form, starea ecranului).
  Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, "value")?.set?.call(el, nou)
  el.dispatchEvent(new Event("input", { bubbles: true }))
}

function Input({ className, type, onBlur, ...props }: React.ComponentProps<"input">) {
  return (
    <InputPrimitive
      type={type}
      onBlur={(e: React.FocusEvent<HTMLInputElement>) => {
        if (props.inputMode === "decimal" && !props.readOnly) rescrieNumarul(e.currentTarget)
        onBlur?.(e)
      }}
      data-slot="input"
      className={cn(
        "h-8 w-full min-w-0 rounded-lg border border-input bg-transparent px-2.5 py-1 text-base transition-colors outline-none file:inline-flex file:h-6 file:border-0 file:bg-transparent file:text-sm file:font-medium file:text-foreground placeholder:text-muted-foreground focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 disabled:pointer-events-none disabled:cursor-not-allowed disabled:bg-input/50 disabled:opacity-50 aria-invalid:border-destructive aria-invalid:ring-3 aria-invalid:ring-destructive/20 md:text-sm dark:bg-input/30 dark:disabled:bg-input/80 dark:aria-invalid:border-destructive/50 dark:aria-invalid:ring-destructive/40",
        className
      )}
      {...props}
    />
  )
}

export { Input }
