import { ArrowDown, ArrowUp, Plus, Trash2 } from 'lucide-react'
import { useFieldArray, useForm, useWatch } from 'react-hook-form'
import { Alegere, Bifa, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import {
  type Banca,
  type CampListaBanca,
  type CategorieOug63,
  type ColoanaListaBanca,
  type FormatFisierBanca,
  type FelSpor,
  type Functie,
  type LocMunca,
  type ModCalculRetinere,
  type ModCalculSpor,
  type Nomenclatoare,
  type Sindicat,
  type Spor,
  type TipPrima,
  type TipRetinere,
  numeCampListaBanca,
  numeCategorieOug63,
  numeFormatFisierBanca,
  trepteSalariu,
} from '@/lib/angajati'
import { formatLei } from '@/lib/format'
import { esteNumar, numar } from '@/lib/formular'
import { citesteFormula, explicatieFormula, type FelCotizatie, scrieFormula, textFormula } from '@/lib/formulaSindicat'
import { numeModCalculRetinere } from '@/lib/luna'
import { da, ListaNomenclator, useSalvareNomenclator } from './comun'

interface Props {
  nom: Nomenclatoare
  poateModifica: boolean
}

const procentText = (n: number) => (n ? String(n).replace('.', ',') : '')
const cerutDenumire = { required: 'Scrieți denumirea.' }

// ------------------------------------------------------------------ funcții

export function Functii({ nom, poateModifica }: Props) {
  return (
    <ListaNomenclator
      randuri={nom.functii}
      coloane={[
        { antet: 'Denumirea', valoare: (r) => r.denumire },
        { antet: 'Conducere', valoare: (r) => da(r.conducere) },
        { antet: 'Studii superioare', valoare: (r) => da(r.studiiSuperioare) },
        { antet: 'Categoria OUG 63/2023', valoare: (r) => (r.categorieOug63 === 'Niciuna' ? '' : numeCategorieOug63[r.categorieOug63]) },
        { antet: 'UMF', valoare: (r) => da(r.umf) },
        { antet: 'Salariile funcției', valoare: (r) => intervalSalarii(r) },
      ]}
      gol="Nicio funcție încă."
      textAdauga="Adaugă o funcție"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularFunctie rand={r} gata={gata} />}
    />
  )
}

/** „4.890 – 6.112 lei” din salariile stabilite ale funcției (gol dacă nu are). */
function intervalSalarii(f: Functie): string {
  const s = trepteSalariu(f.conducere).map(([i]) => f.salariiPeGradatii[i] ?? 0).filter((x) => x > 0)
  if (s.length === 0) return ''
  const [min, max] = [Math.min(...s), Math.max(...s)]
  return min === max ? `${formatLei(min)} lei` : `${formatLei(min)} – ${formatLei(max)} lei`
}

function FormularFunctie({ rand, gata }: { rand?: Functie; gata: () => void }) {
  const form = useForm({
    defaultValues: {
      denumire: rand?.denumire ?? '',
      categorieOug63: rand?.categorieOug63 ?? ('Niciuna' as CategorieOug63),
      conducere: rand?.conducere ?? false,
      studiiSuperioare: rand?.studiiSuperioare ?? false,
      umf: rand?.umf ?? false,
      salariiPeGradatii: (rand?.salariiPeGradatii ?? [0, 0, 0, 0, 0, 0]).map((x) => (x ? String(x) : '')),
    },
  })
  const { trimite, seSalveaza, probleme } = useSalvareNomenclator(form, 'functii', rand?.id,
    (v) => ({ ...v, salariiPeGradatii: v.salariiPeGradatii.map((x) => numar(x) ?? 0) }), gata,
    { adaugat: 'Funcția a fost adăugată.', modificat: 'Funcția a fost modificată.' })
  const e = form.formState.errors
  const conducere = useWatch({ control: form.control, name: 'conducere' })
  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="denumire" eticheta="Denumirea" eroare={e.denumire?.message} lat>
          <Input id="denumire" className="h-9" autoFocus aria-invalid={!!e.denumire} {...form.register('denumire', cerutDenumire)} />
        </Camp>
        <Camp id="categorieOug63" eticheta="Categoria pentru OUG 63/2023" lat>
          <Alegere id="categorieOug63" {...form.register('categorieOug63')}>
            {Object.entries(numeCategorieOug63).map(([k, t]) => <option key={k} value={k}>{t}</option>)}
          </Alegere>
        </Camp>
        <div className="space-y-1 sm:col-span-2 lg:col-span-4">
          <Bifa id="conducere" text="Funcție de conducere" {...form.register('conducere')} />
          <Bifa id="studiiSuperioare" text="Cere studii superioare" {...form.register('studiiSuperioare')} />
          <Bifa id="umf" text="Funcție din învățământul medical universitar (UMF)" {...form.register('umf')} />
        </div>
      </GrilaCampuri>
      <fieldset className="space-y-3">
        <legend className="font-medium">Salariul de bază al funcției, la normă întreagă (lei)</legend>
        <p className="text-sm text-muted-foreground">
          {conducere ? 'Pe gradul funcției de conducere.' : 'Pe gradațiile de vechime.'} Lăsați gol unde nu e stabilit.
          Salariul fiecărui angajat se poate compara apoi cu acesta, la Angajați, „Verificarea încadrării”.
        </p>
        <GrilaCampuri>
          {trepteSalariu(conducere).map(([i, eticheta]) => (
            <Camp key={i} id={`salariu-${i}`} eticheta={eticheta} eroare={e.salariiPeGradatii?.[i]?.message}>
              <Input id={`salariu-${i}`} className="cifre h-9" inputMode="numeric" aria-invalid={!!e.salariiPeGradatii?.[i]}
                {...form.register(`salariiPeGradatii.${i}`, { validate: esteNumar })} />
            </Camp>
          ))}
        </GrilaCampuri>
      </fieldset>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează funcția' : 'Adaugă funcția'} />
    </form>
  )
}

// ------------------------------------------------------------------ locuri de muncă

export function LocuriMunca({ nom, poateModifica }: Props) {
  return (
    <ListaNomenclator
      randuri={nom.locuriMunca}
      coloane={[
        { antet: 'Ordinea', valoare: (r) => r.ordine },
        { antet: 'Denumirea', valoare: (r) => r.denumire },
      ]}
      gol="Niciun loc de muncă încă."
      textAdauga="Adaugă un loc de muncă"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularLocMunca rand={r} gata={gata} />}
    />
  )
}

function FormularLocMunca({ rand, gata }: { rand?: LocMunca; gata: () => void }) {
  const form = useForm({ defaultValues: { denumire: rand?.denumire ?? '', ordine: rand?.ordine ?? '' } })
  const { trimite, seSalveaza, probleme } = useSalvareNomenclator(form, 'locuri-munca', rand?.id,
    (v) => ({ denumire: v.denumire, ordine: v.ordine.trim() }), gata,
    { adaugat: 'Locul de muncă a fost adăugat.', modificat: 'Locul de muncă a fost modificat.' })
  const e = form.formState.errors
  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="denumire" eticheta="Denumirea" eroare={e.denumire?.message} lat>
          <Input id="denumire" className="h-9" autoFocus aria-invalid={!!e.denumire} {...form.register('denumire', cerutDenumire)} />
        </Camp>
        <Camp id="ordine" eticheta="Ordinea în statul de plată" explicatie="De exemplu 01, 02 ...; locurile se așază după ea.">
          <Input id="ordine" className="cifre h-9" {...form.register('ordine')} />
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează locul de muncă' : 'Adaugă locul de muncă'} />
    </form>
  )
}

// ------------------------------------------------------------------ sporuri

const feluriSpor: [FelSpor, string][] = [
  ['Obisnuit', 'Spor obișnuit'],
  ['IndemnizatieConducere', 'Indemnizație de conducere'],
  ['SalariuMerit', 'Salariu de merit'],
  ['ControlFinanciarPreventiv', 'Control financiar preventiv'],
  ['Doctorat', 'Spor pentru doctorat'],
]
const numeFelSpor = Object.fromEntries([...feluriSpor, ['DinProgramulVechi', 'Din programul vechi']]) as Record<FelSpor, string>

function textModSpor(r: Spor) {
  if (r.modCalcul === 'ProcentDinSalariu') return `${procentText(r.procent)}% din salariu`
  if (r.modCalcul === 'SumaFixa') return r.valoareImplicita ? `sumă fixă (de obicei ${formatLei(r.valoareImplicita)} lei)` : 'sumă fixă'
  return 'din programul vechi'
}

export function Sporuri({ nom, poateModifica }: Props) {
  return (
    <ListaNomenclator
      randuri={nom.sporuri}
      coloane={[
        { antet: 'Denumirea', valoare: (r) => r.denumire },
        { antet: 'Felul', valoare: (r) => numeFelSpor[r.fel] },
        { antet: 'Calculul', valoare: textModSpor },
        { antet: 'Și în concediu', valoare: (r) => da(r.sePlatesteSiInConcediu) },
        { antet: 'Intră în salariul de bază', valoare: (r) => da(r.intraInSalariulDeBaza) },
        { antet: 'Temeiul legal', valoare: (r) => r.temeiLegal || 'necompletat' },
      ]}
      gol="Niciun spor încă."
      textAdauga="Adaugă un spor"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularSpor rand={r} gata={gata} />}
    />
  )
}

function FormularSpor({ rand, gata }: { rand?: Spor; gata: () => void }) {
  const form = useForm({
    defaultValues: {
      denumire: rand?.denumire ?? '',
      denumireScurta: rand?.denumireScurta ?? '',
      fel: rand?.fel ?? ('Obisnuit' as FelSpor),
      modCalcul: rand?.modCalcul ?? ('ProcentDinSalariu' as ModCalculSpor),
      procent: rand ? procentText(rand.procent) : '',
      valoareImplicita: rand ? procentText(rand.valoareImplicita) : '',
      sePlatesteSiInConcediu: rand?.sePlatesteSiInConcediu ?? false,
      intraInSalariulDeBaza: rand?.intraInSalariulDeBaza ?? false,
      temeiLegal: rand?.temeiLegal ?? '',
    },
  })
  const { trimite, seSalveaza, probleme } = useSalvareNomenclator(form, 'sporuri', rand?.id,
    (v) => ({
      denumire: v.denumire,
      denumireScurta: v.denumireScurta.trim() || null,
      fel: v.fel,
      modCalcul: v.modCalcul,
      procent: v.modCalcul === 'ProcentDinSalariu' ? (numar(v.procent) ?? 0) : 0,
      valoareImplicita: v.modCalcul === 'SumaFixa' ? (numar(v.valoareImplicita) ?? 0) : 0,
      sePlatesteSiInConcediu: v.fel === 'Obisnuit' && v.sePlatesteSiInConcediu,
      intraInSalariulDeBaza: v.intraInSalariulDeBaza,
      temeiLegal: v.temeiLegal.trim(),
    }), gata, { adaugat: 'Sporul a fost adăugat.', modificat: 'Sporul a fost modificat.' })
  const e = form.formState.errors
  const [fel, mod] = useWatch({ control: form.control, name: ['fel', 'modCalcul'] })
  const vechi = rand?.fel === 'DinProgramulVechi'
  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="denumire" eticheta="Denumirea" eroare={e.denumire?.message} lat>
          <Input id="denumire" className="h-9" autoFocus aria-invalid={!!e.denumire} {...form.register('denumire', cerutDenumire)} />
        </Camp>
        <Camp id="denumireScurta" eticheta="Denumirea scurtă" eroare={e.denumireScurta?.message} explicatie="Pentru capul de tabel; goală: se face singură.">
          <Input id="denumireScurta" className="h-9" {...form.register('denumireScurta')} />
        </Camp>
        <Camp id="fel" eticheta="Felul sporului" eroare={e.fel?.message}>
          <Alegere id="fel" aria-invalid={!!e.fel} {...form.register('fel')}>
            {feluriSpor.map(([k, t]) => <option key={k} value={k}>{t}</option>)}
            {vechi && <option value="DinProgramulVechi">Din programul vechi (neschimbat)</option>}
          </Alegere>
        </Camp>
        <Camp id="modCalcul" eticheta="Se calculează ca" eroare={e.modCalcul?.message}>
          <Alegere id="modCalcul" aria-invalid={!!e.modCalcul} {...form.register('modCalcul')}>
            <option value="ProcentDinSalariu">Procent din salariu</option>
            <option value="SumaFixa">Sumă fixă</option>
            {rand?.modCalcul === 'DinProgramulVechi' && <option value="DinProgramulVechi">Ca în programul vechi (neschimbat)</option>}
          </Alegere>
        </Camp>
        {mod === 'ProcentDinSalariu' && (
          <Camp id="procent" eticheta="Procentul (%)" eroare={e.procent?.message}>
            <Input id="procent" className="cifre h-9" inputMode="decimal" aria-invalid={!!e.procent}
              {...form.register('procent', { required: 'Scrieți procentul.', validate: esteNumar })} />
          </Camp>
        )}
        {mod === 'SumaFixa' && (
          <Camp id="valoareImplicita" eticheta="Suma obișnuită (lei)" eroare={e.valoareImplicita?.message} explicatie="Se propune la acordare; fiecare angajat are suma lui.">
            <Input id="valoareImplicita" className="cifre h-9" inputMode="decimal" aria-invalid={!!e.valoareImplicita}
              {...form.register('valoareImplicita', { validate: esteNumar })} />
          </Camp>
        )}
        <Camp id="temeiLegal" eticheta="Temeiul legal" eroare={e.temeiLegal?.message} lat
          explicatie="Ex.: art. 7 din anexa nr. II la Legea-cadru nr. 153/2017. Apare în transparența veniturilor salariale.">
          <Input id="temeiLegal" className="h-9" maxLength={300} aria-invalid={!!e.temeiLegal} {...form.register('temeiLegal')} />
        </Camp>
        <div className="space-y-1 sm:col-span-2 lg:col-span-4">
          {fel === 'Obisnuit' && <Bifa id="sePlatesteSiInConcediu" text="Se plătește și în zilele de concediu de odihnă" {...form.register('sePlatesteSiInConcediu')} />}
          <Bifa id="intraInSalariulDeBaza" text="Intră în salariul de bază" {...form.register('intraInSalariulDeBaza')} />
        </div>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează sporul' : 'Adaugă sporul'} />
    </form>
  )
}

// ------------------------------------------------------------------ tipuri de reținere

const categoriiRetinere: [TipRetinere['categorie'], string][] = [
  ['Alta', 'Altă reținere'],
  ['Poprire', 'Poprire'],
  ['Chirie', 'Chirie'],
  ['ComisionCec', 'Comision CEC'],
]
const numeCategorieRetinere = Object.fromEntries(categoriiRetinere) as Record<TipRetinere['categorie'], string>

function textRetinere(r: TipRetinere) {
  if (r.modCalcul === 'SumaFixa' || r.modCalcul === 'DinProgramulVechi') return numeModCalculRetinere[r.modCalcul]
  return `${procentText(r.procent)}% ${numeModCalculRetinere[r.modCalcul].replace(/^procent /, '')}`
}

export function TipuriRetinere({ nom, poateModifica }: Props) {
  return (
    <ListaNomenclator
      randuri={nom.tipuriRetinere}
      coloane={[
        { antet: 'Denumirea', valoare: (r) => r.denumire },
        { antet: 'Calculul', valoare: textRetinere },
        { antet: 'Categoria', valoare: (r) => numeCategorieRetinere[r.categorie] },
        { antet: 'Avans', valoare: (r) => (r.esteAvans ? 'Avans' : r.esteAvansConcediu ? 'Avans de concediu' : '') },
      ]}
      gol="Niciun tip de reținere încă (rate, popriri, chirii ...)."
      textAdauga="Adaugă un tip de reținere"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularTipRetinere rand={r} gata={gata} />}
    />
  )
}

function FormularTipRetinere({ rand, gata }: { rand?: TipRetinere; gata: () => void }) {
  const form = useForm({
    defaultValues: {
      denumire: rand?.denumire ?? '',
      modCalcul: rand?.modCalcul ?? ('SumaFixa' as ModCalculRetinere),
      procent: rand ? procentText(rand.procent) : '',
      categorie: rand?.categorie ?? ('Alta' as TipRetinere['categorie']),
      avans: rand?.esteAvans ? 'avans' : rand?.esteAvansConcediu ? 'concediu' : '',
    },
  })
  const { trimite, seSalveaza, probleme } = useSalvareNomenclator(form, 'tipuri-retinere', rand?.id,
    (v) => ({
      denumire: v.denumire,
      modCalcul: v.modCalcul,
      procent: v.modCalcul === 'SumaFixa' || v.modCalcul === 'DinProgramulVechi' ? 0 : (numar(v.procent) ?? 0),
      categorie: v.categorie,
      esteAvans: v.avans === 'avans',
      esteAvansConcediu: v.avans === 'concediu',
    }), gata, { adaugat: 'Tipul de reținere a fost adăugat.', modificat: 'Tipul de reținere a fost modificat.' })
  const e = form.formState.errors
  const mod = useWatch({ control: form.control, name: 'modCalcul' })
  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="denumire" eticheta="Denumirea" eroare={e.denumire?.message} lat>
          <Input id="denumire" className="h-9" autoFocus aria-invalid={!!e.denumire} {...form.register('denumire', cerutDenumire)} />
        </Camp>
        <Camp id="modCalcul" eticheta="Se calculează ca" eroare={e.modCalcul?.message} lat>
          <Alegere id="modCalcul" aria-invalid={!!e.modCalcul} {...form.register('modCalcul')}>
            <option value="SumaFixa">Sumă fixă (scrisă la fiecare angajat)</option>
            <option value="ProcentDinVenitulBrut">Procent din venitul brut</option>
            <option value="ProcentDinSalariulTarifar">Procent din salariul de încadrare</option>
            <option value="ProcentDinSalariulZilelorLucrate">Procent din salariul zilelor lucrate</option>
            {rand?.modCalcul === 'DinProgramulVechi' && <option value="DinProgramulVechi">Ca în programul vechi (neschimbat)</option>}
          </Alegere>
        </Camp>
        {mod !== 'SumaFixa' && mod !== 'DinProgramulVechi' && (
          <Camp id="procent" eticheta="Procentul (%)" eroare={e.procent?.message}>
            <Input id="procent" className="cifre h-9" inputMode="decimal" aria-invalid={!!e.procent}
              {...form.register('procent', { required: 'Scrieți procentul.', validate: esteNumar })} />
          </Camp>
        )}
        <Camp id="categorie" eticheta="Categoria">
          <Alegere id="categorie" {...form.register('categorie')}>
            {categoriiRetinere.map(([k, t]) => <option key={k} value={k}>{t}</option>)}
          </Alegere>
        </Camp>
        <Camp id="avans" eticheta="Este un avans?" eroare={e.avans?.message}>
          <Alegere id="avans" {...form.register('avans')}>
            <option value="">Nu</option>
            <option value="avans">Avans din salariu</option>
            <option value="concediu">Avans de concediu</option>
          </Alegere>
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează tipul' : 'Adaugă tipul'} />
    </form>
  )
}

// ------------------------------------------------------------------ sindicate

function textCotizatie(r: Sindicat) {
  const text = textFormula(r.formula)
  return r.plafon > 0 ? `${text}, cel mult ${formatLei(r.plafon)} lei` : text
}

export function Sindicate({ nom, poateModifica }: Props) {
  return (
    <ListaNomenclator
      randuri={nom.sindicate}
      coloane={[
        { antet: 'Denumirea', valoare: (r) => r.denumire },
        { antet: 'Cotizația', valoare: textCotizatie },
      ]}
      gol="Niciun sindicat încă."
      textAdauga="Adaugă un sindicat"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularSindicat rand={r} gata={gata} />}
    />
  )
}

function FormularSindicat({ rand, gata }: { rand?: Sindicat; gata: () => void }) {
  const citit = rand ? citesteFormula(rand.formula) : { fel: 'brut' as FelCotizatie, valoare: '' }
  const form = useForm({
    defaultValues: {
      denumire: rand?.denumire ?? '',
      fel: citit.fel,
      valoare: citit.valoare,
      formula: rand?.formula ?? '',
      plafon: rand?.plafon ? procentText(rand.plafon) : '',
    },
  })
  const { trimite, seSalveaza, probleme } = useSalvareNomenclator(form, 'sindicate', rand?.id,
    (v) => ({ denumire: v.denumire, formula: scrieFormula(v.fel, v.valoare, v.formula), plafon: numar(v.plafon) ?? 0 }), gata,
    { adaugat: 'Sindicatul a fost adăugat.', modificat: 'Sindicatul a fost modificat.' })
  const e = form.formState.errors
  const fel = useWatch({ control: form.control, name: 'fel' })
  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="denumire" eticheta="Denumirea" eroare={e.denumire?.message} lat>
          <Input id="denumire" className="h-9" autoFocus aria-invalid={!!e.denumire} {...form.register('denumire', cerutDenumire)} />
        </Camp>
        <Camp id="fel" eticheta="Cotizația lunară">
          <Alegere id="fel" {...form.register('fel')}>
            <option value="brut">Procent din venitul brut</option>
            <option value="baza">Procent din salariul de bază</option>
            <option value="fixa">Sumă fixă</option>
            <option value="formula">Altă formulă</option>
          </Alegere>
        </Camp>
        {fel === 'formula' ? (
          <Camp id="formula" eticheta="Formula" eroare={e.formula?.message} explicatie={explicatieFormula}>
            <Input id="formula" className="h-9 font-mono" aria-invalid={!!e.formula} {...form.register('formula', { required: 'Scrieți formula.' })} />
          </Camp>
        ) : (
          <Camp id="valoare" eticheta={fel === 'fixa' ? 'Suma (lei)' : 'Procentul (%)'} eroare={e.valoare?.message ?? e.formula?.message}>
            <Input id="valoare" className="cifre h-9" inputMode="decimal" aria-invalid={!!e.valoare}
              {...form.register('valoare', { required: fel === 'fixa' ? 'Scrieți suma.' : 'Scrieți procentul.', validate: esteNumar })} />
          </Camp>
        )}
        <Camp id="plafon" eticheta="Cel mult (lei)" eroare={e.plafon?.message} explicatie="Gol: fără plafon.">
          <Input id="plafon" className="cifre h-9" inputMode="decimal" aria-invalid={!!e.plafon} {...form.register('plafon', { validate: esteNumar })} />
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează sindicatul' : 'Adaugă sindicatul'} />
    </form>
  )
}

// ------------------------------------------------------------------ bănci

export function Banci({ nom, poateModifica }: Props) {
  return (
    <ListaNomenclator
      randuri={nom.banci}
      coloane={[
        { antet: 'Numele', valoare: (r) => r.nume },
        { antet: 'Codul din IBAN', valoare: (r) => r.codIban, cifre: true },
        { antet: 'Fișierul pentru bancă', valoare: (r) => numeFormatFisierBanca[r.formatFisier] },
        { antet: 'Contul spitalului', valoare: (r) => r.contPlatitor, cifre: true },
        { antet: 'Plata pe card', valoare: (r) => da(r.card) },
      ]}
      gol="Nicio bancă încă."
      textAdauga="Adaugă o bancă"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularBanca rand={r} gata={gata} />}
    />
  )
}

const coloaneImplicite: ColoanaListaBanca[] = [
  { titlu: 'Cont IBAN', camp: 'Iban' },
  { titlu: 'Nume', camp: 'Nume' },
  { titlu: 'Prenume', camp: 'Prenume' },
  { titlu: 'CNP', camp: 'Cnp' },
  { titlu: 'Suma', camp: 'Suma' },
]

interface ValoriBanca {
  nume: string
  card: boolean
  codIban: string
  formatFisier: FormatFisierBanca
  contPlatitor: string
  conventie: string
  valutaCont: string
  coloaneLista: ColoanaListaBanca[]
}

function FormularBanca({ rand, gata }: { rand?: Banca; gata: () => void }) {
  const form = useForm<ValoriBanca>({
    defaultValues: {
      nume: rand?.nume ?? '',
      card: rand?.card ?? true,
      codIban: rand?.codIban ?? '',
      formatFisier: rand?.formatFisier ?? 'ListaExcel',
      contPlatitor: rand?.contPlatitor ?? '',
      conventie: rand?.conventie ?? '',
      valutaCont: rand?.valutaCont ?? '',
      coloaneLista: rand?.coloaneLista.length ? rand.coloaneLista : coloaneImplicite,
    },
  })
  const coloane = useFieldArray({ control: form.control, name: 'coloaneLista' })
  const format = useWatch({ control: form.control, name: 'formatFisier' })
  const { trimite, seSalveaza, probleme } = useSalvareNomenclator(form, 'banci', rand?.id, (v) => v, gata,
    { adaugat: 'Banca a fost adăugată.', modificat: 'Banca a fost modificată.' })
  const e = form.formState.errors
  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      {/* Două coloane: în panoul îngust de lângă listă, patru ar înghesui explicațiile. */}
      <div className="grid gap-x-6 gap-y-4 sm:grid-cols-2">
        <Camp id="nume" eticheta="Numele băncii" eroare={e.nume?.message} lat>
          <Input id="nume" className="h-9" autoFocus aria-invalid={!!e.nume} {...form.register('nume', { required: 'Scrieți numele băncii.' })} />
        </Camp>
        <Camp id="codIban" eticheta="Codul băncii din IBAN" eroare={e.codIban?.message}
          explicatie="Literele 5–8 din IBAN (ex. RNCB la BCR): după ele programul recunoaște banca fiecărui cont.">
          <Input id="codIban" className="cifre h-9 w-32 uppercase" maxLength={4} aria-invalid={!!e.codIban} {...form.register('codIban')} />
        </Camp>
        <Camp id="formatFisier" eticheta="Fișierul pentru bancă" eroare={e.formatFisier?.message}>
          <Alegere id="formatFisier" {...form.register('formatFisier')}>
            {(Object.keys(numeFormatFisierBanca) as FormatFisierBanca[]).map((f) => (
              <option key={f} value={f}>{numeFormatFisierBanca[f]}</option>
            ))}
          </Alegere>
        </Camp>
        <Camp id="contPlatitor" eticheta="Contul spitalului la această bancă (IBAN)" eroare={e.contPlatitor?.message} lat
          explicatie={format === 'Bcr' ? 'Contul curent de virare a salariilor; e cerut de fișierul BCR.' : 'Contul din care se plătesc salariile (opțional).'}>
          <Input id="contPlatitor" className="cifre h-9" aria-invalid={!!e.contPlatitor} {...form.register('contPlatitor')} />
        </Camp>
        {format === 'Bcr' && (
          <Camp id="conventie" eticheta="Convenția cu banca" eroare={e.conventie?.message}
            explicatie="Primul câmp al fișierului BCR (în instrucțiunile BCR: OPM).">
            <Input id="conventie" className="h-9 w-40" maxLength={20} aria-invalid={!!e.conventie} {...form.register('conventie')} />
          </Camp>
        )}
        {format === 'Bcr' && (
          <Camp id="valutaCont" eticheta="Valuta contului" eroare={e.valutaCont?.message}
            explicatie="Cum o cere banca în fișier. Gol înseamnă ROL, ca în exemplul BCR; dacă banca cere RON, scrieți RON.">
            <Input id="valutaCont" className="h-9 w-24 uppercase" maxLength={3} placeholder="ROL" aria-invalid={!!e.valutaCont}
              {...form.register('valutaCont')} />
          </Camp>
        )}
        <div className="flex items-end sm:col-span-2">
          <Bifa id="card" text="Salariile se plătesc pe card la această bancă" {...form.register('card')} />
        </div>
      </div>

      <fieldset className="space-y-2">
        <legend className="text-sm font-medium">Coloanele listei Excel</legend>
        <p className="text-sm text-muted-foreground">
          În ordinea din listă. Lista trebuie să aibă cel puțin contul și suma.
        </p>
        <ProblemeFormular probleme={e.coloaneLista?.message ? [e.coloaneLista.message] : []} />
        <ol className="space-y-2">
          {coloane.fields.map((f, i) => (
            <li key={f.id} className="flex items-center gap-2">
              <span className="cifre w-6 text-right text-sm text-muted-foreground">{i + 1}.</span>
              <Input aria-label={`Titlul coloanei ${i + 1}`} className="h-9 min-w-0 flex-1"
                {...form.register(`coloaneLista.${i}.titlu`, { required: 'Scrieți titlul coloanei.' })} />
              <Alegere aria-label={`Ce conține coloana ${i + 1}`} className="min-w-0 flex-1" {...form.register(`coloaneLista.${i}.camp`)}>
                {(Object.keys(numeCampListaBanca) as CampListaBanca[]).map((c) => (
                  <option key={c} value={c}>{numeCampListaBanca[c]}</option>
                ))}
              </Alegere>
              <Button type="button" variant="ghost" size="icon" aria-label={`Mută coloana ${i + 1} mai sus`} disabled={i === 0}
                onClick={() => coloane.move(i, i - 1)}><ArrowUp /></Button>
              <Button type="button" variant="ghost" size="icon" aria-label={`Mută coloana ${i + 1} mai jos`} disabled={i === coloane.fields.length - 1}
                onClick={() => coloane.move(i, i + 1)}><ArrowDown /></Button>
              <Button type="button" variant="ghost" size="icon" aria-label={`Scoate coloana ${i + 1}`} disabled={coloane.fields.length === 1}
                onClick={() => coloane.remove(i)}><Trash2 /></Button>
            </li>
          ))}
        </ol>
        <Button type="button" variant="outline" size="sm" onClick={() => coloane.append({ titlu: '', camp: 'Nume' })}>
          <Plus />
          Adaugă o coloană
        </Button>
      </fieldset>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează banca' : 'Adaugă banca'} />
    </form>
  )
}

// ------------------------------------------------------------------ tipuri de primă

export function TipuriPrima({ nom, poateModifica }: Props) {
  return (
    <ListaNomenclator
      randuri={nom.tipuriPrima}
      coloane={[
        { antet: 'Denumirea', valoare: (r) => r.denumire },
      ]}
      gol="Niciun tip de primă încă."
      textAdauga="Adaugă un tip de primă"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularTipPrima rand={r} gata={gata} />}
    />
  )
}

function FormularTipPrima({ rand, gata }: { rand?: TipPrima; gata: () => void }) {
  const form = useForm({ defaultValues: { denumire: rand?.denumire ?? '' } })
  // Calculul ia suma primei ca brută; marcajul „net” din programul vechi se păstrează neschimbat, dar nu se oferă.
  const { trimite, seSalveaza, probleme } = useSalvareNomenclator(form, 'tipuri-prima', rand?.id,
    (v) => ({ denumire: v.denumire, sumaBruta: rand?.sumaBruta ?? true }), gata,
    { adaugat: 'Tipul de primă a fost adăugat.', modificat: 'Tipul de primă a fost modificat.' })
  const e = form.formState.errors
  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="denumire" eticheta="Denumirea" eroare={e.denumire?.message} lat>
          <Input id="denumire" className="h-9" autoFocus aria-invalid={!!e.denumire} {...form.register('denumire', cerutDenumire)} />
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează tipul' : 'Adaugă tipul'} />
    </form>
  )
}
