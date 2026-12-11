import { ChevronLeft, ChevronRight } from 'lucide-react'
import { type ComponentProps, type Ref, useRef, useState } from 'react'
import type { UseFormRegisterReturn } from 'react-hook-form'
import { Alegere } from '@/components/formular'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { citesteData, dataRo } from '@/lib/data'
import { cn } from '@/lib/utils'

// Datele și lunile se scriu ca în România (15.09.2026, „septembrie 2026”), oricare ar fi limba browserului: câmpurile
// native ale browserului arată formatul și numele lunilor în limba lui (pe un Windows în engleză, „October 2026”).

const luni = ['ianuarie', 'februarie', 'martie', 'aprilie', 'mai', 'iunie', 'iulie', 'august', 'septembrie',
  'octombrie', 'noiembrie', 'decembrie']

const doua = (n: number) => String(n).padStart(2, '0')

/**
 * Câmp de dată în formatul românesc (zz.ll.aaaa), pentru formularele cu react-hook-form: se folosește ca un câmp
 * obișnuit, `<InputData {...form.register('deLa', { validate: esteData })} />`. În formular valoarea e „2026-09-15”
 * (sau gol); pe ecran, 15.09.2026. Ce nu e o dată ajunge în formular ca atare și e oprit de `esteData`.
 */
export function InputData({
  name,
  onChange,
  onBlur,
  ref,
  anImplicit,
  className,
  value,
  ...rest
}: Omit<ComponentProps<'input'>, 'onChange' | 'onBlur' | 'ref' | 'name' | 'value'> &
  Partial<UseFormRegisterReturn> & { anImplicit?: number; value?: string }) {
  const [text, setText] = useState(() => dataRo(value))
  const valoare = useRef(value ?? '')
  const camp = useRef<HTMLInputElement | null>(null)
  // Folosit și fără react-hook-form, cu `value` (ca „2026-09-15”) și `onChange` (primește `target.value` la fel):
  // o valoare nouă venită din afară se arată; cea trimisă de câmp însuși nu schimbă ce se tastează.
  const [cunoscuta, setCunoscuta] = useState(value)
  if (value !== undefined && value !== cunoscuta) {
    setCunoscuta(value)
    setText(dataRo(value))
  }
  // Ce vede react-hook-form în locul câmpului: valoarea ca „2026-09-15”; ce i se dă se arată ca 15.09.2026.
  const pentruFormular = useRef({
    name,
    type: 'text',
    get value() {
      return valoare.current
    },
    set value(v: string) {
      valoare.current = v ?? ''
      setText(dataRo(v))
    },
    focus: () => camp.current?.focus(),
  })

  function trimite(t: string, laIesire: boolean) {
    const iso = citesteData(t, anImplicit)
    valoare.current = iso ?? t.trim()
    setCunoscuta(valoare.current)
    if (laIesire && iso) setText(dataRo(iso))
    const ev = { target: { name, value: valoare.current }, type: laIesire ? 'blur' : 'change' }
    return laIesire ? onBlur?.(ev) : onChange?.(ev)
  }

  return (
    <Input
      {...rest}
      ref={(el: HTMLInputElement | null) => {
        camp.current = el
        ;(ref as Ref<unknown> & ((i: unknown) => void) | undefined)?.(el ? pentruFormular.current : null)
      }}
      name={name}
      type="text"
      inputMode="numeric"
      autoComplete="off"
      placeholder="zz.ll.aaaa"
      className={cn('cifre', className)}
      value={text}
      onChange={(e) => {
        setText(e.target.value)
        void trimite(e.target.value, false)
      }}
      onBlur={(e) => void trimite(e.target.value, true)}
    />
  )
}

/** „2026-09” ± n luni. */
function adunaLuni(luna: string, n: number): string {
  const [a, l] = luna.split('-').map(Number)
  const d = new Date(a, l - 1 + n, 1)
  return `${d.getFullYear()}-${doua(d.getMonth() + 1)}`
}

/**
 * Alegerea unei luni („2026-09”): luna din listă (în română), anul scris și săgețile pentru luna de dinainte / următoare.
 * `id` e al listei lunilor (eticheta câmpului); anul are eticheta „Anul”.
 */
export function AlegereLuna({
  id,
  valoare,
  schimba,
  disabled,
  invalid,
}: {
  id: string
  valoare: string
  schimba: (luna: string) => void
  disabled?: boolean
  invalid?: boolean
}) {
  const [an, luna] = (valoare || '').split('-')
  const [anScris, setAnScris] = useState<string | null>(null)
  const alege = (a: string, l: string) => {
    if (/^\d{4}$/.test(a) && /^\d{2}$/.test(l)) schimba(`${a}-${l}`)
  }
  return (
    <div className="flex items-center gap-1.5">
      <Button type="button" variant="outline" size="icon" className="size-9" aria-label="Luna de dinainte" disabled={disabled || !valoare}
        onClick={() => schimba(adunaLuni(valoare, -1))}>
        <ChevronLeft />
      </Button>
      <Alegere id={id} className="w-36" value={luna ?? ''} disabled={disabled} aria-invalid={invalid}
        onChange={(e) => alege(an ?? String(new Date().getFullYear()), e.target.value)}>
        {!luna && <option value="">Alegeți luna</option>}
        {luni.map((n, i) => <option key={n} value={doua(i + 1)}>{n}</option>)}
      </Alegere>
      <Input
        aria-label="Anul"
        className="cifre h-9 w-20"
        inputMode="numeric"
        maxLength={4}
        disabled={disabled}
        aria-invalid={invalid}
        value={anScris ?? an ?? ''}
        onChange={(e) => {
          setAnScris(e.target.value)
          if (/^\d{4}$/.test(e.target.value)) alege(e.target.value, luna || '01')
        }}
        onBlur={() => setAnScris(null)}
      />
      <Button type="button" variant="outline" size="icon" className="size-9" aria-label="Luna următoare" disabled={disabled || !valoare}
        onClick={() => schimba(adunaLuni(valoare, 1))}>
        <ChevronRight />
      </Button>
    </div>
  )
}
