import { Plus, Trash2 } from 'lucide-react'
import type { ReactNode } from 'react'
import { type FieldError, get, useFieldArray, useFormContext, useFormState, useWatch } from 'react-hook-form'
import { Alegere, Bifa, Camp, GrilaCampuri } from '@/components/formular'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { type Nomenclatoare, numeCategorieOug63, numeFelContract, numeRuda } from '@/lib/angajati'
import { esteIntreg, esteNumar, numar } from '@/lib/formular'
import type { ValoriIntretinut } from '@/lib/valoriAngajat'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'

// Câmpurile unui angajat, folosite la angajare (cu prefix: „persoana.”, „contract.” ...) și la modificările din fișă
// (fără prefix). Stau într-un <FormProvider>; valorile au forma din `@/lib/valoriAngajat`.

/** Numele câmpurilor cu prefixul lor, id-urile lor în pagină și greșelile lor. */
function useCampuri(prefix: string) {
  const form = useFormContext()
  const { errors } = useFormState({ control: form.control })
  const cale = (nume: string) => `${prefix}${nume}`
  const id = (nume: string) => cale(nume).replace(/\./g, '-')
  const eroare = (nume: string) => (get(errors, cale(nume)) as FieldError | undefined)?.message
  return { form, cale, id, eroare }
}

/** Datele personale și persoanele în întreținere. La angajare CNP-ul se scrie la primul pas, deci aici lipsește. */
export function CampuriPersonale({ prefix = '', nom, faraCnp }: { prefix?: string; nom?: Nomenclatoare; faraCnp?: boolean }) {
  const { form, cale, id, eroare } = useCampuri(prefix)
  const persoane = useFieldArray({ control: form.control, name: cale('persoaneIntretinere') })
  const text = (nume: string, eticheta: string, optiuni: { lat?: boolean; obligatoriu?: string } = {}) => (
    <Camp id={id(nume)} eticheta={eticheta} eroare={eroare(nume)} lat={optiuni.lat}>
      <Input
        id={id(nume)}
        className="h-9"
        aria-invalid={!!eroare(nume)}
        {...form.register(cale(nume), optiuni.obligatoriu ? { validate: (v: string) => v.trim() !== '' || optiuni.obligatoriu } : {})}
      />
    </Camp>
  )
  const nou: ValoriIntretinut = { nume: '', prenume: '', cnp: '', ruda: 'Copil', inIntretinere: true, laScoala: false }
  const eroareLista = eroare('persoaneIntretinere') ?? eroare('persoaneIntretinere.root')

  return (
    <div className="space-y-6">
      <GrilaCampuri>
        {!faraCnp && (
          <Camp id={id('cnp')} eticheta="CNP" eroare={eroare('cnp')}>
            <Input id={id('cnp')} className="cifre h-9" inputMode="numeric" maxLength={13} aria-invalid={!!eroare('cnp')} {...form.register(cale('cnp'))} />
          </Camp>
        )}
        {text('nume', 'Nume', { obligatoriu: 'Scrieți numele.' })}
        {text('prenume', 'Prenume', { obligatoriu: 'Scrieți prenumele.' })}
        {text('initiala', 'Inițiala tatălui')}
        {text('numeAnterior', 'Nume anterior')}
        {text('serieActIdentitate', 'Serie și număr act')}
        {text('actEliberatDe', 'Eliberat de')}
        <Camp id={id('dataActIdentitate')} eticheta="Data eliberării" eroare={eroare('dataActIdentitate')}>
          <InputData id={id('dataActIdentitate')} className="h-9" {...form.register(cale('dataActIdentitate'), { validate: esteData })} />
        </Camp>
        {text('strada', 'Strada', { lat: true })}
        {text('numar', 'Număr')}
        {text('bloc', 'Bloc')}
        {text('scara', 'Scara')}
        {text('etaj', 'Etaj')}
        {text('apartament', 'Apartament')}
        {text('localitate', 'Localitate')}
        {text('judet', 'Județ')}
        {text('telefon', 'Telefon')}
        <Camp id={id('gradHandicapId')} eticheta="Grad de handicap" eroare={eroare('gradHandicapId')}>
          <Alegere id={id('gradHandicapId')} {...form.register(cale('gradHandicapId'))}>
            <option value="">Nu are</option>
            {nom?.gradeHandicap.map((g) => <option key={g.id} value={g.id}>{g.denumire}</option>)}
          </Alegere>
        </Camp>
        <Camp id={id('pensie')} eticheta="Pensionar" eroare={eroare('pensie')}>
          <Alegere id={id('pensie')} {...form.register(cale('pensie'))}>
            <option value="nu">Nu</option>
            <option value="limita">Pensie pentru limită de vârstă</option>
            <option value="alta">Alt fel de pensie</option>
          </Alegere>
        </Camp>
        <div className="flex items-end">
          <Bifa id={id('elevStudent')} text="Elev sau student" {...form.register(cale('elevStudent'))} />
        </div>
      </GrilaCampuri>

      <fieldset className="space-y-3">
        <legend className="mb-2 font-medium">Persoane în întreținere</legend>
        {persoane.fields.length === 0 && <p className="text-sm text-muted-foreground">Nicio persoană în întreținere.</p>}
        {persoane.fields.map((f, i) => {
          const camp = (nume: string) => `persoaneIntretinere.${i}.${nume}`
          return (
            <div key={f.id} className="grid items-start gap-3 border-t pt-3 sm:grid-cols-[1fr_1fr_1fr_1fr_auto]">
              <Camp id={id(camp('nume'))} eticheta="Nume" eroare={eroare(camp('nume'))}>
                <Input id={id(camp('nume'))} className="h-9" aria-invalid={!!eroare(camp('nume'))} {...form.register(cale(camp('nume')))} />
              </Camp>
              <Camp id={id(camp('prenume'))} eticheta="Prenume" eroare={eroare(camp('prenume'))}>
                <Input id={id(camp('prenume'))} className="h-9" aria-invalid={!!eroare(camp('prenume'))} {...form.register(cale(camp('prenume')))} />
              </Camp>
              <Camp id={id(camp('cnp'))} eticheta="CNP" eroare={eroare(camp('cnp'))}>
                <Input
                  id={id(camp('cnp'))}
                  className="cifre h-9"
                  inputMode="numeric"
                  maxLength={13}
                  aria-invalid={!!eroare(camp('cnp'))}
                  {...form.register(cale(camp('cnp')))}
                />
              </Camp>
              <Camp id={id(camp('ruda'))} eticheta="Rudă">
                <Alegere id={id(camp('ruda'))} {...form.register(cale(camp('ruda')))}>
                  {Object.entries(numeRuda).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
                </Alegere>
              </Camp>
              <Button
                type="button"
                variant="ghost"
                className="mt-6 h-9"
                aria-label={`Scoate persoana ${i + 1} din întreținere`}
                onClick={() => persoane.remove(i)}
              >
                <Trash2 />
              </Button>
              <div className="flex flex-wrap gap-x-6 sm:col-span-5">
                <Bifa id={id(camp('in'))} text="În întreținere (intră la deducere)" {...form.register(cale(camp('inIntretinere')))} />
                <Bifa id={id(camp('scoala'))} text="Copil la școală (deducere suplimentară)" {...form.register(cale(camp('laScoala')))} />
              </div>
            </div>
          )
        })}
        {eroareLista && <p className="text-sm text-destructive">{eroareLista}</p>}
        <Button type="button" variant="outline" className="h-9" onClick={() => persoane.append(nou)}>
          <Plus />
          Adaugă o persoană
        </Button>
      </fieldset>
    </div>
  )
}

/** Datele contractului care nu țin de o perioadă: fel, bancă și cont, sindicat, scutiri. */
export function CampuriContract({ prefix = '', nom }: { prefix?: string; nom?: Nomenclatoare }) {
  const { form, cale, id, eroare } = useCampuri(prefix)
  return (
    <GrilaCampuri>
      <Camp id={id('nrContract')} eticheta="Număr contract" eroare={eroare('nrContract')}>
        <Input id={id('nrContract')} className="cifre h-9" inputMode="numeric" aria-invalid={!!eroare('nrContract')} {...form.register(cale('nrContract'), { validate: esteIntreg('Scrieți doar numărul contractului, fără an, de exemplu 123.') })} />
      </Camp>
      <Camp id={id('fel')} eticheta="Fel" eroare={eroare('fel')}>
        <Alegere id={id('fel')} {...form.register(cale('fel'))}>
          {Object.entries(numeFelContract).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
        </Alegere>
      </Camp>
      <Camp id={id('locDeMuncaPrincipal')} eticheta="Loc de muncă" explicatie="Deducerea personală se dă doar la locul principal.">
        <Alegere id={id('locDeMuncaPrincipal')} {...form.register(cale('locDeMuncaPrincipal'))}>
          <option value="da">Principal</option>
          <option value="nu">Secundar (cumul)</option>
        </Alegere>
      </Camp>
      <Camp id={id('temporar')} eticheta="Durata">
        <Alegere id={id('temporar')} {...form.register(cale('temporar'))}>
          <option value="nu">Nedeterminată</option>
          <option value="da">Determinată</option>
        </Alegere>
      </Camp>
      <Camp id={id('bancaId')} eticheta="Banca" eroare={eroare('bancaId')}>
        <Alegere id={id('bancaId')} aria-invalid={!!eroare('bancaId')} {...form.register(cale('bancaId'))}>
          <option value="">Fără bancă (plată în numerar)</option>
          {nom?.banci.map((b) => <option key={b.id} value={b.id}>{b.nume}</option>)}
        </Alegere>
      </Camp>
      <Camp id={id('contBancar')} eticheta="Cont (IBAN) sau card" eroare={eroare('contBancar')} lat>
        <Input id={id('contBancar')} className="cifre h-9" aria-invalid={!!eroare('contBancar')} {...form.register(cale('contBancar'))} />
      </Camp>
      <Camp id={id('sindicatId')} eticheta="Sindicat" eroare={eroare('sindicatId')}>
        <Alegere id={id('sindicatId')} aria-invalid={!!eroare('sindicatId')} {...form.register(cale('sindicatId'))}>
          <option value="">Nu e membru</option>
          {nom?.sindicate.map((s) => <option key={s.id} value={s.id}>{s.denumire}</option>)}
        </Alegere>
      </Camp>
      <Camp id={id('sursaFinantare')} eticheta="Sursa de finanțare">
        <Input id={id('sursaFinantare')} className="h-9" {...form.register(cale('sursaFinantare'))} />
      </Camp>
      <Camp id={id('casaAsigurari')} eticheta="Casa de sănătate" eroare={eroare('casaAsigurari')} lat>
        <Alegere id={id('casaAsigurari')} aria-invalid={!!eroare('casaAsigurari')} {...form.register(cale('casaAsigurari'))}>
          <option value="">Casa spitalului (din setări)</option>
          {nom?.caseSanatate.map((c) => <option key={c.cod} value={c.cod}>{c.denumire}</option>)}
        </Alegere>
      </Camp>
      <div className="flex flex-col justify-end sm:col-span-2">
        <Bifa id={id('faraImpozit')} text="Scutit de impozit" {...form.register(cale('faraImpozit'))} />
        <Bifa id={id('faraBonuri')} text="Fără bonuri (tichete)" {...form.register(cale('faraBonuri'))} />
      </div>
    </GrilaCampuri>
  )
}

/** Funcția, locul de muncă, programul și salariul de încadrare. Data de la care se aplică o pune formularul. */
export function CampuriIncadrare({ prefix = '', nom, inainte }: { prefix?: string; nom?: Nomenclatoare; inainte?: ReactNode }) {
  const { form, cale, id, eroare } = useCampuri(prefix)
  const functieAleasa = useWatch({ control: form.control, name: cale('functieId') }) as string
  const functie = nom?.functii.find((x) => String(x.id) === functieAleasa)
  const alegere = (nume: string, eticheta: string, gol: string, lista: { id: number; denumire: string }[] | undefined, mesaj: string) => (
    <Camp id={id(nume)} eticheta={eticheta} eroare={eroare(nume)} lat>
      <Alegere id={id(nume)} aria-invalid={!!eroare(nume)} {...form.register(cale(nume), { required: mesaj })}>
        <option value="">{gol}</option>
        {lista?.map((x) => <option key={x.id} value={x.id}>{x.denumire}</option>)}
      </Alegere>
    </Camp>
  )
  return (
    <GrilaCampuri>
      {inainte}
      <Camp id={id('salariuTarifar')} eticheta="Salariul de încadrare (lei)" eroare={eroare('salariuTarifar')}>
        <Input
          id={id('salariuTarifar')}
          className="cifre h-9"
          inputMode="decimal"
          aria-invalid={!!eroare('salariuTarifar')}
          {...form.register(cale('salariuTarifar'), {
            validate: (v: string) => (numar(v) ?? 0) > 0 || 'Scrieți salariul de încadrare, în lei.',
          })}
        />
      </Camp>
      <Camp
        id={id('salariuMartie2018')}
        eticheta="Salariul din martie 2018 (lei)"
        eroare={eroare('salariuMartie2018')}
        explicatie="Pentru acest post. La el se calculează gărzile și orele suplimentare, de noapte și duble. Gol dacă nu are."
      >
        <Input
          id={id('salariuMartie2018')}
          className="cifre h-9"
          inputMode="decimal"
          aria-invalid={!!eroare('salariuMartie2018')}
          {...form.register(cale('salariuMartie2018'), { validate: esteNumar })}
        />
      </Camp>
      {alegere('functieId', 'Funcția', 'Alegeți funcția', nom?.functii, 'Alegeți funcția.')}
      {alegere('locMuncaId', 'Locul de muncă', 'Alegeți locul de muncă', nom?.locuriMunca, 'Alegeți locul de muncă.')}
      {alegere('regimLucruId', 'Programul de lucru', 'Alegeți programul', nom?.regimuriLucru, 'Alegeți programul de lucru.')}
      <Camp
        id={id('categorieOug63')}
        eticheta="Categoria OUG 63/2023"
        explicatie={functie ? `După funcție: ${numeCategorieOug63[functie.categorieOug63].toLowerCase()}.` : undefined}
        lat
      >
        <Alegere id={id('categorieOug63')} {...form.register(cale('categorieOug63'))}>
          <option value="">După funcție</option>
          {Object.entries(numeCategorieOug63).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
        </Alegere>
      </Camp>
      <Camp id={id('conditiiMunca')} eticheta="Condițiile de muncă" eroare={eroare('conditiiMunca')}
        explicatie="Deosebite sau speciale: spitalul plătește în plus CAS (4% sau 8%)." lat>
        <Alegere id={id('conditiiMunca')} aria-invalid={!!eroare('conditiiMunca')} {...form.register(cale('conditiiMunca'))}>
          {(nom?.conditiiMunca ?? [{ cod: 0, denumire: 'Condiții normale' }]).map((c) => <option key={c.cod} value={c.cod}>{c.denumire}</option>)}
        </Alegere>
      </Camp>
      <Camp id={id('grad')} eticheta="Gradul profesional">
        <Input id={id('grad')} className="h-9" placeholder="ex. principal" {...form.register(cale('grad'))} />
      </Camp>
      <Camp id={id('specialitate')} eticheta="Specialitatea">
        <Input id={id('specialitate')} className="h-9" {...form.register(cale('specialitate'))} />
      </Camp>
    </GrilaCampuri>
  )
}

/** Vechimea în muncă la o dată. */
export function CampuriVechime({ prefix = '', explicatieData = 'Gol înseamnă data angajării.' }: { prefix?: string; explicatieData?: string }) {
  const { form, cale, id, eroare } = useCampuri(prefix)
  const cifra = (nume: string, eticheta: string) => (
    <Camp id={id(nume)} eticheta={eticheta} eroare={eroare(nume)}>
      <Input id={id(nume)} className="cifre h-9" inputMode="numeric" aria-invalid={!!eroare(nume)} {...form.register(cale(nume))} />
    </Camp>
  )
  return (
    <GrilaCampuri>
      {cifra('ani', 'Ani')}
      {cifra('luni', 'Luni')}
      {cifra('zile', 'Zile')}
      <Camp id={id('laData')} eticheta="La data" eroare={eroare('laData')} explicatie={explicatieData}>
        <InputData id={id('laData')} className="h-9" {...form.register(cale('laData'), { validate: esteData })} />
      </Camp>
    </GrilaCampuri>
  )
}
