import { useForm, useWatch } from 'react-hook-form'
import { Alegere, Bifa, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Input } from '@/components/ui/input'
import {
  type Banca,
  type CategorieOug63,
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
  numeCategorieOug63,
} from '@/lib/angajati'
import { formatLei } from '@/lib/format'
import { esteNumar, numar } from '@/lib/formular'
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
      ]}
      gol="Nicio funcție încă."
      textAdauga="Adaugă o funcție"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularFunctie rand={r} gata={gata} />}
    />
  )
}

function FormularFunctie({ rand, gata }: { rand?: Functie; gata: () => void }) {
  const form = useForm({
    defaultValues: {
      denumire: rand?.denumire ?? '',
      categorieOug63: rand?.categorieOug63 ?? ('Niciuna' as CategorieOug63),
      conducere: rand?.conducere ?? false,
      studiiSuperioare: rand?.studiiSuperioare ?? false,
      umf: rand?.umf ?? false,
    },
  })
  const { trimite, seSalveaza, probleme } = useSalvareNomenclator(form, 'functii', rand?.id, (v) => v, gata,
    { adaugat: 'Funcția a fost adăugată.', modificat: 'Funcția a fost modificată.' })
  const e = form.formState.errors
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

type FelCotizatie = 'brut' | 'baza' | 'fixa' | 'formula'

/** Formulele obișnuite, ca să nu fie scrise de mână: „VenitBrut1 * 1 / 100” → procent 1 din venitul brut. */
function citesteFormula(formula: string): { fel: FelCotizatie; valoare: string } {
  const f = formula.trim()
  const procent = /^(VenitBrut1|SalBazaZl)\s*\*\s*(\d+(?:\.\d+)?)\s*\/\s*100$/i.exec(f)
  if (procent) return { fel: procent[1].toLowerCase() === 'venitbrut1' ? 'brut' : 'baza', valoare: procent[2].replace('.', ',') }
  if (/^\d+(\.\d+)?$/.test(f)) return { fel: 'fixa', valoare: f.replace('.', ',') }
  return { fel: 'formula', valoare: '' }
}

function scrieFormula(fel: FelCotizatie, valoare: string, formula: string): string {
  const n = String(numar(valoare) ?? 0)
  if (fel === 'brut') return `VenitBrut1 * ${n} / 100`
  if (fel === 'baza') return `SalBazaZl * ${n} / 100`
  if (fel === 'fixa') return n
  return formula
}

function textCotizatie(r: Sindicat) {
  const c = citesteFormula(r.formula)
  const text = c.fel === 'brut' ? `${c.valoare}% din venitul brut`
    : c.fel === 'baza' ? `${c.valoare}% din salariul de bază`
      : c.fel === 'fixa' ? (c.valoare === '0' ? 'fără cotizație calculată' : `${c.valoare} lei pe lună`)
        : r.formula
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
          <Camp id="formula" eticheta="Formula" eroare={e.formula?.message} explicatie="Ex. VenitBrut1 * 1 / 100 (VenitBrut1: venitul brut fără concediile medicale).">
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
        { antet: 'Plata pe card', valoare: (r) => da(r.card) },
      ]}
      gol="Nicio bancă încă."
      textAdauga="Adaugă o bancă"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularBanca rand={r} gata={gata} />}
    />
  )
}

function FormularBanca({ rand, gata }: { rand?: Banca; gata: () => void }) {
  const form = useForm({ defaultValues: { nume: rand?.nume ?? '', card: rand?.card ?? true } })
  const { trimite, seSalveaza, probleme } = useSalvareNomenclator(form, 'banci', rand?.id, (v) => v, gata,
    { adaugat: 'Banca a fost adăugată.', modificat: 'Banca a fost modificată.' })
  const e = form.formState.errors
  return (
    <form className="space-y-4" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="nume" eticheta="Numele băncii" eroare={e.nume?.message} lat>
          <Input id="nume" className="h-9" autoFocus aria-invalid={!!e.nume} {...form.register('nume', { required: 'Scrieți numele băncii.' })} />
        </Camp>
        <div className="flex items-end sm:col-span-2">
          <Bifa id="card" text="Salariile se plătesc pe card la această bancă" {...form.register('card')} />
        </div>
      </GrilaCampuri>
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
