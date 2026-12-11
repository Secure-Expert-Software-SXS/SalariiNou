import { useForm, useWatch } from 'react-hook-form'
import { Alegere, Bifa, ButoaneFormular, Camp, ProblemeFormular } from '@/components/formular'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import type { Nomenclatoare } from '@/lib/angajati'
import { api } from '@/lib/api'
import { cheiCalcul } from '@/lib/calcul'
import { formatData, formatLei, formatNumar } from '@/lib/format'
import { esteNumar, numar, useTrimitere } from '@/lib/formular'
import { citesteFormula, explicatieFormula, type FelCotizatie, scrieFormula, textFormula } from '@/lib/formulaSindicat'
import type { ElementCod, Setare } from '@/lib/setari'
import { Istoric } from './Istoric'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'

export interface Context {
  nom: Nomenclatoare
  bazeCalcul: ElementCod[]
}

/** Ce scrie explicația pentru o valoare goală sau 0 („Gol = salariul de bază.” → „Salariul de bază”). */
function sensGol(explicatie: string, prefix: 'Gol' | '0'): string | null {
  const m = new RegExp(`(?:^|\\. )${prefix} = ([^.]+)`).exec(explicatie)
  if (!m) return null
  const t = m[1].trim()
  return t.charAt(0).toUpperCase() + t.slice(1)
}

/** Valoarea unei setări în cuvinte, cum o citește un contabil. */
export function textValoare(s: Setare, valoare: string, ctx: Context): string {
  const v = valoare.trim()
  const n = Number(v)
  const zero = sensGol(s.explicatie, '0')
  switch (s.tip) {
    case 'DaNu':
      return v === '1' ? 'Da' : 'Nu'
    case 'Numar':
      return n === 0 && zero ? zero : formatNumar(n)
    case 'Suma':
      return n === 0 && zero ? zero : `${formatLei(n)} lei`
    case 'Procent':
      return `${formatNumar(n)}%`
    case 'Data':
      return v ? formatData(v) : (sensGol(s.explicatie, 'Gol') ?? 'Necompletată')
    case 'Formula':
      return textFormula(v, 'Nu se calculează')
    case 'BazaCalcul':
      return v ? (ctx.bazeCalcul.find((b) => b.cod === v.toUpperCase())?.denumire ?? v) : (sensGol(s.explicatie, 'Gol') ?? 'Salariul de bază')
    case 'TipRetinere':
      return v === '0' ? (zero ?? 'Niciuna') : (ctx.nom.tipuriRetinere.find((t) => String(t.id) === v)?.denumire ?? 'Reținere ștearsă din listă')
    case 'TipSpor':
      return v === '0' ? (zero ?? 'Niciunul') : (ctx.nom.sporuri.find((t) => String(t.id) === v)?.denumire ?? 'Spor șters din listă')
    case 'Text':
    case 'Email':
    case 'CodCaen':
      return v || (sensGol(s.explicatie, 'Gol') ?? 'Necompletat')
    case 'CasaSanatate':
      return v ? (ctx.nom.caseSanatate.find((c) => c.cod === v)?.denumire ?? v) : 'Necompletată'
    case 'ListaTipuriGarda': {
      const nume = v.split(',').filter(Boolean).map((id) => ctx.nom.tipuriGarda.find((t) => String(t.id) === id)?.denumire ?? id)
      return nume.length ? nume.join(', ') : 'Niciunul'
    }
  }
}

/** Un rând din lista setărilor: denumirea, explicația, valoarea din luna de lucru și modificarea ei pe loc. */
export function SetareRand({
  s,
  ctx,
  poateModifica,
  deschis,
  deschide,
  inchide,
}: {
  s: Setare
  ctx: Context
  poateModifica: boolean
  deschis: boolean
  deschide?: () => void
  inchide: () => void
}) {
  // Explicațiile de forma „Gol = …” sau „0 = …” se văd deja în valoare; formula are alcătuirea ei în formular.
  const explicatie = s.tip === 'Formula' ? '' : s.explicatie.replace(/\s*(?:Gol|0) = [^.]+\./g, '').trim()
  return (
    <li className="grid gap-x-6 gap-y-2 border-b py-3 last:border-b-0 md:grid-cols-[minmax(0,1fr)_minmax(0,18rem)_auto]">
      <div className="min-w-0 space-y-0.5">
        <p id={`setare-${s.cod}`}>{s.denumire}</p>
        {explicatie && <p className="text-sm text-muted-foreground">{explicatie}</p>}
        <Istoric
          id={`istoric-${s.cod}`}
          perioade={s.istoric.map((p) => ({ ...p, text: textValoare(s, p.valoare, ctx) }))}
        />
      </div>
      {deschis ? (
        <div className="md:col-span-2">
          <FormularSetare s={s} ctx={ctx} gata={inchide} />
        </div>
      ) : (
        <>
          <p className="font-medium" aria-describedby={`setare-${s.cod}`}>
            {textValoare(s, s.valoare, ctx)}
            {s.implicita && <span className="ml-2 text-sm font-normal text-muted-foreground">(valoarea obișnuită)</span>}
          </p>
          {poateModifica && (
            <div className="md:text-right">
              <Button variant="outline" size="sm" disabled={!deschide} onClick={deschide} aria-label={`Modifică: ${s.denumire}`}>
                Modifică
              </Button>
            </div>
          )}
        </>
      )}
    </li>
  )
}

interface Valori {
  valoare: string
  fel: FelCotizatie | 'nimic'
  formula: string
  garzi: string[]
}

function valoriInitiale(s: Setare): Valori {
  const v = s.valoare.trim()
  const gol: Valori = { valoare: v, fel: 'fixa', formula: '', garzi: [] }
  switch (s.tip) {
    case 'Numar':
    case 'Suma':
    case 'Procent':
      return { ...gol, valoare: v.replace('.', ',') }
    case 'Formula': {
      if (v === '0') return { ...gol, fel: 'nimic', valoare: '' }
      const c = citesteFormula(v)
      return { ...gol, fel: c.fel, valoare: c.valoare, formula: c.fel === 'formula' ? v : '' }
    }
    case 'ListaTipuriGarda':
      return { ...gol, garzi: v.split(',').filter(Boolean) }
    case 'BazaCalcul':
      // Codurile bazelor sunt cu majuscule (din programul vechi pot veni scrise „SalT201803”).
      return { ...gol, valoare: v.toUpperCase() }
    default:
      return gol
  }
}

function valoareDeTrimis(s: Setare, v: Valori): string {
  switch (s.tip) {
    case 'Numar':
    case 'Suma':
    case 'Procent':
      return String(numar(v.valoare) ?? 0)
    case 'Formula':
      return v.fel === 'nimic' ? '0' : scrieFormula(v.fel, v.valoare, v.formula)
    case 'ListaTipuriGarda':
      return v.garzi.join(',')
    default:
      return v.valoare
  }
}

function FormularSetare({ s, ctx, gata }: { s: Setare; ctx: Context; gata: () => void }) {
  const form = useForm<Valori>({ defaultValues: valoriInitiale(s) })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) => api.put(`/api/spital/setari/${s.cod}`, { valoare: valoareDeTrimis(s, v) }),
    { deReincarcat: [['setari'], ...cheiCalcul], confirmare: 'Setarea a fost schimbată.', dupa: gata },
  )
  const e = form.formState.errors
  const fel = useWatch({ control: form.control, name: 'fel' })
  const eroare = e.valoare?.message

  let camp
  switch (s.tip) {
    case 'DaNu':
      camp = (
        <Camp id="valoare" eticheta="Valoarea" eroare={eroare}>
          <Alegere id="valoare" autoFocus {...form.register('valoare')}>
            <option value="1">Da</option>
            <option value="0">Nu</option>
          </Alegere>
        </Camp>
      )
      break
    case 'Numar':
    case 'Suma':
    case 'Procent':
      camp = (
        <Camp id="valoare" eticheta={s.tip === 'Suma' ? 'Suma (lei)' : s.tip === 'Procent' ? 'Procentul (%)' : 'Numărul'} eroare={eroare}
          explicatie={sensGol(s.explicatie, '0') ? `0: ${sensGol(s.explicatie, '0')!.toLowerCase()}.` : undefined}>
          <Input id="valoare" className="cifre h-9" inputMode="decimal" autoFocus aria-invalid={!!eroare}
            {...form.register('valoare', { required: 'Scrieți o valoare (0 dacă nu se folosește).', validate: esteNumar })} />
        </Camp>
      )
      break
    case 'Data':
      camp = (
        <Camp id="valoare" eticheta="Data" eroare={eroare} explicatie={sensGol(s.explicatie, 'Gol') ? `Fără dată: ${sensGol(s.explicatie, 'Gol')!.toLowerCase()}.` : undefined}>
          <InputData id="valoare" className="cifre h-9" autoFocus aria-invalid={!!eroare} {...form.register('valoare', { validate: esteData })} />
        </Camp>
      )
      break
    case 'Text':
    case 'Email':
    case 'CodCaen': {
      const gol = sensGol(s.explicatie, 'Gol')
      camp = (
        <Camp id="valoare" eticheta={s.tip === 'CodCaen' ? 'Codul CAEN' : s.denumire} eroare={eroare}
          explicatie={gol ? `Gol: ${gol.toLowerCase()}.` : undefined}>
          <Input id="valoare" className={s.tip === 'CodCaen' ? 'cifre h-9 w-32' : 'h-9'} autoFocus aria-invalid={!!eroare}
            type={s.tip === 'Email' ? 'email' : 'text'} inputMode={s.tip === 'CodCaen' ? 'numeric' : undefined}
            maxLength={s.tip === 'CodCaen' ? 4 : undefined} {...form.register('valoare')} />
        </Camp>
      )
      break
    }
    case 'CasaSanatate':
      camp = (
        <Camp id="valoare" eticheta="Casa de sănătate" eroare={eroare}>
          <Alegere id="valoare" autoFocus aria-invalid={!!eroare} {...form.register('valoare')}>
            <option value="">Necompletată</option>
            {ctx.nom.caseSanatate.map((c) => <option key={c.cod} value={c.cod}>{c.denumire}</option>)}
          </Alegere>
        </Camp>
      )
      break
    case 'BazaCalcul': {
      const gol = sensGol(s.explicatie, 'Gol') ?? 'Salariul de bază'
      const cunoscuta = !s.valoare || ctx.bazeCalcul.some((b) => b.cod === s.valoare.trim().toUpperCase())
      camp = (
        <Camp id="valoare" eticheta="Baza de calcul" eroare={eroare}>
          <Alegere id="valoare" autoFocus aria-invalid={!!eroare} {...form.register('valoare')}>
            <option value="">{gol}</option>
            {ctx.bazeCalcul.map((b) => <option key={b.cod} value={b.cod}>{b.denumire}</option>)}
            {!cunoscuta && <option value={s.valoare.trim().toUpperCase()}>{s.valoare}</option>}
          </Alegere>
        </Camp>
      )
      break
    }
    case 'TipRetinere':
    case 'TipSpor': {
      const lista = s.tip === 'TipRetinere' ? ctx.nom.tipuriRetinere : ctx.nom.sporuri
      const nimic = sensGol(s.explicatie, '0') ?? (s.tip === 'TipRetinere' ? 'Niciuna' : 'Niciunul')
      camp = (
        <Camp id="valoare" eticheta={s.tip === 'TipRetinere' ? 'Reținerea' : 'Sporul'} eroare={eroare}
          explicatie={lista.length === 0 ? 'Lista e goală: adăugați-o întâi în Nomenclatoare.' : undefined}>
          <Alegere id="valoare" autoFocus aria-invalid={!!eroare} {...form.register('valoare')}>
            <option value="0">{nimic}</option>
            {lista.map((t) => <option key={t.id} value={String(t.id)}>{t.denumire}</option>)}
          </Alegere>
        </Camp>
      )
      break
    }
    case 'ListaTipuriGarda':
      camp = (
        <fieldset className="space-y-1">
          <legend className="text-sm font-medium">Tipurile de gardă</legend>
          {ctx.nom.tipuriGarda.map((t) => (
            <Bifa key={t.id} id={`garda-${t.id}`} text={t.denumire} value={String(t.id)} {...form.register('garzi')} />
          ))}
          {eroare && <p className="text-sm text-destructive">{eroare}</p>}
        </fieldset>
      )
      break
    case 'Formula':
      camp = (
        <div className="grid gap-x-6 gap-y-4 sm:grid-cols-2">
          <Camp id="fel" eticheta="Se calculează">
            <Alegere id="fel" autoFocus {...form.register('fel')}>
              <option value="nimic">Nu se calculează</option>
              <option value="brut">Procent din venitul brut</option>
              <option value="baza">Procent din salariul de bază</option>
              <option value="fixa">Sumă fixă</option>
              <option value="formula">Altă formulă</option>
            </Alegere>
          </Camp>
          {fel === 'formula' ? (
            <Camp id="formula" eticheta="Formula" eroare={e.formula?.message ?? eroare} explicatie={explicatieFormula}>
              <Input id="formula" className="h-9 font-mono" aria-invalid={!!(e.formula ?? eroare)}
                {...form.register('formula', { required: 'Scrieți formula.' })} />
            </Camp>
          ) : fel !== 'nimic' && (
            <Camp id="valoare" eticheta={fel === 'fixa' ? 'Suma (lei)' : 'Procentul (%)'} eroare={eroare}>
              <Input id="valoare" className="cifre h-9" inputMode="decimal" aria-invalid={!!eroare}
                {...form.register('valoare', { required: fel === 'fixa' ? 'Scrieți suma.' : 'Scrieți procentul.', validate: esteNumar })} />
            </Camp>
          )}
          {fel === 'nimic' && eroare && <p className="text-sm text-destructive sm:col-span-2">{eroare}</p>}
        </div>
      )
      break
  }

  return (
    <form className="space-y-3" onSubmit={trimite} noValidate aria-label={`Modifică: ${s.denumire}`}>
      <ProblemeFormular probleme={probleme} />
      <div className="max-w-xl">{camp}</div>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} />
    </form>
  )
}
