import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { type ReactNode, useEffect, useRef, useState } from 'react'
import { type UseFormReturn, useForm, useWatch } from 'react-hook-form'
import { Alegere, Bifa, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Input } from '@/components/ui/input'
import type { Nomenclatoare } from '@/lib/angajati'
import { api, EroareApi } from '@/lib/api'
import { formatData, formatLei } from '@/lib/format'
import { esteNumar, numar, sauNull, useTrimitere } from '@/lib/formular'
import {
  type CalculConcediuMedical,
  type ConcediuMedical,
  type LocPrescriere,
  type LunaAngajat,
  type MotivPlataPrimaZi,
  cheiLuna,
} from '@/lib/luna'
import { ListaLunii } from './comun'
import { InputData } from '@/components/data'
import { esteData } from '@/lib/data'

interface Valori {
  tipConcediuMedicalId: string
  seria: string
  numar: string
  deLa: string
  panaLa: string
  dataCertificat: string
  codDiagnostic: string
  /**
   * „” = se stabilește singur; „da” / „nu” = ales de mână; „afara” = în continuarea unui certificat care nu e în program
   * (de la alt angajator sau de dinainte de acest program), cu datele celui inițial scrise de mână.
   */
  continuare: '' | 'da' | 'nu' | 'afara'
  seriaInitial: string
  numarInitial: string
  dataInceputInitial: string
  cnpCopil: string
  codUrgenta: string
  codBoalaContagioasa: string
  motivPlataPrimaZi: MotivPlataPrimaZi
  bazaManuala: boolean
  bazaCalcul: string
  zileBazaCalcul: string
  locPrescriere: LocPrescriere
  /** Unde s-a prescris: „ambulatoriu”, „spitalizare” sau nespecificat. */
  prescris: '' | 'ambulatoriu' | 'spitalizare'
  sectieSpital: string
  programNationalSanatate: boolean
  urgenta: boolean
  itmDsp: boolean
  numeMedic: string
  nrAvizMedicExpert: string
  /** Se plătește cu certificatul și o diferență de indemnizație pentru luna anterioară (D112: D_20a, D_21a). */
  diferenta: boolean
  diferentaUnitate: string
  diferentaAsigurari: string
}

const motive: [MotivPlataPrimaZi, string][] = [
  ['NuEsteCazul', 'Nu se plătește (regula obișnuită)'],
  ['ConcediuExclus', 'Se plătește: tip de concediu exceptat de lege'],
  ['Spitalizare', 'Se plătește: spitalizare'],
  ['ProgramNationalSanatate', 'Se plătește: boală din programul național de sănătate'],
]

const locuri: [LocPrescriere, string][] = [
  ['Nespecificat', 'Alegeți'],
  ['MedicFamilie', 'Medicul de familie'],
  ['Spital', 'Spitalul'],
  ['Ambulatoriu', 'Ambulatoriul de specialitate'],
  ['CasaDeAsigurari', 'Casa de asigurări de sănătate'],
]

/** Câmpurile cerute în plus de felul concediului (după categoria din nomenclator). */
function ceCere(nom: Nomenclatoare, tipId: string) {
  const categorie = nom.tipuriConcediuMedical.find((t) => String(t.id) === tipId)?.categorie ?? ''
  return {
    cnpCopil: categorie.includes('CopilBolnav'),
    codUrgenta: categorie.includes('Urgenta'),
    codBoalaContagioasa: categorie.includes('BoalaInfectoContagioasa'),
  }
}

/**
 * Motivul propus pentru plata primei zile, ca în programul vechi: tipul exceptat de lege, apoi spitalizarea, apoi
 * programul național de sănătate. Omul îl poate schimba.
 */
function motivPropus(nom: Nomenclatoare, v: Valori): MotivPlataPrimaZi {
  if (nom.tipuriConcediuMedical.find((t) => String(t.id) === v.tipConcediuMedicalId)?.scutitNeplataPrimaZi) return 'ConcediuExclus'
  if (v.prescris === 'spitalizare') return 'Spitalizare'
  if (v.programNationalSanatate) return 'ProgramNationalSanatate'
  return 'NuEsteCazul'
}

/** Ce se trimite la server (la salvare și la calculul de dinainte). */
function corp(v: Valori, nom: Nomenclatoare) {
  const cere = ceCere(nom, v.tipConcediuMedicalId)
  return {
    tipConcediuMedicalId: Number(v.tipConcediuMedicalId) || 0,
    seria: v.seria.trim(),
    numar: v.numar.trim(),
    deLa: v.deLa,
    panaLa: v.panaLa,
    dataCertificat: sauNull(v.dataCertificat),
    codDiagnostic: sauNull(v.codDiagnostic),
    continuare: v.continuare === '' ? null : v.continuare !== 'nu',
    // Datele certificatului inițial se trimit doar când acela nu e în program.
    seriaInitial: v.continuare === 'afara' ? v.seriaInitial.trim() : null,
    numarInitial: v.continuare === 'afara' ? v.numarInitial.trim() : null,
    dataInceputInitial: v.continuare === 'afara' ? sauNull(v.dataInceputInitial) : null,
    // Câmpurile pe care tipul nu le cere nu se trimit (o valoare rămasă de la alt tip ar fi verificată degeaba).
    cnpCopil: cere.cnpCopil ? sauNull(v.cnpCopil) : null,
    codUrgenta: cere.codUrgenta ? sauNull(v.codUrgenta) : null,
    codBoalaContagioasa: cere.codBoalaContagioasa ? sauNull(v.codBoalaContagioasa) : null,
    motivPlataPrimaZi: v.motivPlataPrimaZi,
    bazaCalcul: v.bazaManuala ? numar(v.bazaCalcul) : null,
    zileBazaCalcul: v.bazaManuala ? numar(v.zileBazaCalcul) : null,
    locPrescriere: v.locPrescriere,
    ambulatoriu: v.prescris === 'ambulatoriu',
    spitalizare: v.prescris === 'spitalizare',
    sectieSpital: v.prescris === 'spitalizare' ? sauNull(v.sectieSpital) : null,
    programNationalSanatate: v.programNationalSanatate,
    urgenta: v.urgenta,
    itmDsp: v.itmDsp,
    numeMedic: sauNull(v.numeMedic),
    nrAvizMedicExpert: sauNull(v.nrAvizMedicExpert),
    diferentaUnitate: v.diferenta ? (numar(v.diferentaUnitate) ?? 0) : 0,
    diferentaAsigurari: v.diferenta ? (numar(v.diferentaAsigurari) ?? 0) : 0,
  }
}

const sumaPlatita = (r: ConcediuMedical) => r.sumaUnitate + r.sumaBuget + r.sumaFaambp

/**
 * Certificatele de concediu medical ale lunii. Baza de calcul, procentul și indemnizația pe zi se văd înainte de
 * salvare; cât plătește spitalul și cât bugetul (FNUASS, FAAMBP) se stabilește la calculul lunii.
 */
export function ConcediiMedicale({ l, nom, poateModifica }: { l: LunaAngajat; nom: Nomenclatoare; poateModifica: boolean }) {
  return (
    <ListaLunii
      marca={l.marca}
      cale="concedii-medicale"
      randuri={l.concediiMedicale}
      coloane={[
        { antet: 'Certificatul', valoare: (r) => `${r.seria} ${r.numar}${r.continuare ? ' (continuare)' : ''}` },
        { antet: 'Tipul', valoare: (r) => r.tip },
        { antet: 'De la', valoare: (r) => formatData(r.deLa) },
        { antet: 'Până la', valoare: (r) => formatData(r.panaLa) },
        { antet: 'Zile', cifre: true, valoare: (r) => r.zileCalendaristice },
        { antet: 'Indemnizația pe zi', cifre: true, valoare: (r) => `${formatLei(r.indemnizatieZilnica)} lei` },
        {
          antet: 'Total',
          cifre: true,
          valoare: (r) => (sumaPlatita(r) > 0 ? `${formatLei(sumaPlatita(r))} lei` : <span className="text-muted-foreground">la calculul lunii</span>),
        },
      ]}
      gol="Niciun concediu medical în această lună."
      textAdauga="Adaugă un certificat medical"
      poateModifica={poateModifica}
      formular={(r, gata) => <FormularCertificat l={l} nom={nom} rand={r} gata={gata} />}
      descriere={(r) => `certificatul seria ${r.seria} nr. ${r.numar}`}
    />
  )
}

function valoriInitiale(rand?: ConcediuMedical): Valori {
  return {
    tipConcediuMedicalId: rand?.tipConcediuMedicalId ? String(rand.tipConcediuMedicalId) : '',
    seria: rand?.seria ?? '',
    numar: rand?.numar ?? '',
    deLa: rand?.deLa ?? '',
    panaLa: rand?.panaLa ?? '',
    // Data eliberării se arată doar când diferă de prima zi (gol înseamnă prima zi).
    dataCertificat: rand?.dataCertificat && rand.dataCertificat !== rand.deLa ? rand.dataCertificat : '',
    codDiagnostic: rand?.codDiagnostic ?? '',
    continuare: rand ? (rand.continuareDinAfara ? 'afara' : rand.continuare ? 'da' : 'nu') : '',
    seriaInitial: rand?.continuareDinAfara ? rand.seriaInitial : '',
    numarInitial: rand?.continuareDinAfara ? rand.numarInitial : '',
    dataInceputInitial: rand?.continuareDinAfara ? (rand.dataInceputInitial ?? '') : '',
    cnpCopil: rand?.cnpCopil ?? '',
    codUrgenta: rand?.codUrgenta ?? '',
    codBoalaContagioasa: rand?.codBoalaContagioasa ?? '',
    motivPlataPrimaZi: rand?.motivPlataPrimaZi ?? 'NuEsteCazul',
    // Baza scrisă de mână (din adeverință) rămâne la o corectare: altfel s-ar socoti din nou din program (auditul, U3).
    bazaManuala: !!rand?.bazaScrisaDeMana,
    bazaCalcul: rand?.bazaScrisaDeMana ? String(rand.bazaCalcul).replace('.', ',') : '',
    zileBazaCalcul: rand?.bazaScrisaDeMana ? String(rand.zileBazaCalcul) : '',
    locPrescriere: rand?.locPrescriere ?? 'Nespecificat',
    prescris: rand?.spitalizare ? 'spitalizare' : rand?.ambulatoriu ? 'ambulatoriu' : '',
    sectieSpital: rand?.sectieSpital ?? '',
    programNationalSanatate: rand?.programNationalSanatate ?? false,
    urgenta: rand?.urgenta ?? false,
    itmDsp: rand?.itmDsp ?? false,
    numeMedic: rand?.numeMedic ?? '',
    nrAvizMedicExpert: rand?.nrAvizMedicExpert ?? '',
    diferenta: !!rand && (rand.diferentaUnitate !== 0 || rand.diferentaAsigurari !== 0),
    diferentaUnitate: rand?.diferentaUnitate ? String(rand.diferentaUnitate) : '',
    diferentaAsigurari: rand?.diferentaAsigurari ? String(rand.diferentaAsigurari) : '',
  }
}

const alteDate: (keyof Valori)[] = ['prescris', 'sectieSpital', 'numeMedic', 'nrAvizMedicExpert']

function FormularCertificat({ l, nom, rand, gata }: { l: LunaAngajat; nom: Nomenclatoare; rand?: ConcediuMedical; gata: () => void }) {
  const form = useForm<Valori>({ defaultValues: valoriInitiale(rand) })
  const [alteDeschise, setAlteDeschise] = useState(
    !!rand && (rand.ambulatoriu || rand.spitalizare || !!rand.numeMedic || !!rand.nrAvizMedicExpert),
  )
  const cale = `/api/spital/angajati/${l.marca}/concedii-medicale`
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) => (rand ? api.put(`${cale}/${rand.id}`, corp(v, nom)) : api.post(cale, corp(v, nom))),
    {
      deReincarcat: cheiLuna(l.marca),
      confirmare: rand ? 'Certificatul a fost modificat.' : 'Certificatul a fost adăugat.',
      dupa: gata,
      // O greșeală la datele de la sfârșit deschide partea lor, ca să se vadă.
      laEroare: (cai) => {
        if (cai.some((c) => alteDate.includes(c as keyof Valori))) setAlteDeschise(true)
        const primul = cai[0]
        if (primul) setTimeout(() => form.setFocus(primul as keyof Valori), 0)
      },
    },
  )
  const e = form.formState.errors
  const v = useWatch({ control: form.control }) as Valori
  const cere = ceCere(nom, v.tipConcediuMedicalId)
  const propus = motivPropus(nom, v)
  const scutit = propus === 'ConcediuExclus'

  // Motivul se schimbă singur cu propunerea, cât timp omul n-a ales altul de mână.
  const ultimulPropus = useRef(propus)
  useEffect(() => {
    const actual = form.getValues('motivPlataPrimaZi')
    if (actual === 'NuEsteCazul' || actual === ultimulPropus.current) form.setValue('motivPlataPrimaZi', propus)
    ultimulPropus.current = propus
  }, [propus, form])

  return (
    <form className="space-y-6" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <div className="grid gap-8 xl:grid-cols-[minmax(0,1fr)_18rem]">
        <div className="min-w-0 space-y-6">
          <fieldset className="space-y-3">
            <legend className="mb-2 text-sm font-medium">Certificatul</legend>
            <GrilaCampuri ingusta>
              <Camp id="tipConcediuMedicalId" eticheta="Codul de indemnizație" eroare={e.tipConcediuMedicalId?.message} lat>
                <Alegere
                  id="tipConcediuMedicalId"
                  autoFocus
                  aria-invalid={!!e.tipConcediuMedicalId}
                  {...form.register('tipConcediuMedicalId', { required: 'Alegeți codul de indemnizație de pe certificat.' })}
                >
                  <option value="">Alegeți codul</option>
                  {nom.tipuriConcediuMedical.map((t) => <option key={t.id} value={t.id}>{t.denumire}</option>)}
                </Alegere>
              </Camp>
              <Camp id="seria" eticheta="Seria" eroare={e.seria?.message}>
                <Input id="seria" className="h-9 uppercase" autoComplete="off" aria-invalid={!!e.seria} {...form.register('seria', { required: 'Scrieți seria certificatului.' })} />
              </Camp>
              <Camp id="numar" eticheta="Numărul" eroare={e.numar?.message}>
                <Input id="numar" className="cifre h-9" inputMode="numeric" autoComplete="off" aria-invalid={!!e.numar} {...form.register('numar', { required: 'Scrieți numărul certificatului.' })} />
              </Camp>
              <Camp id="deLa" eticheta="De la" eroare={e.deLa?.message}>
                <InputData id="deLa" className="h-9" aria-invalid={!!e.deLa} {...form.register('deLa', { required: 'Scrieți prima zi a concediului.', validate: esteData })} />
              </Camp>
              <Camp id="panaLa" eticheta="Până la (inclusiv)" eroare={e.panaLa?.message}>
                <InputData id="panaLa" className="h-9" aria-invalid={!!e.panaLa} {...form.register('panaLa', { required: 'Scrieți ultima zi a concediului.', validate: esteData })} />
              </Camp>
              <Camp id="codDiagnostic" eticheta="Codul de diagnostic" eroare={e.codDiagnostic?.message}>
                <Input id="codDiagnostic" className="h-9 uppercase" autoComplete="off" aria-invalid={!!e.codDiagnostic} {...form.register('codDiagnostic')} />
              </Camp>
              <Camp id="locPrescriere" eticheta="Cine l-a eliberat" eroare={e.locPrescriere?.message}>
                <Alegere
                  id="locPrescriere"
                  aria-invalid={!!e.locPrescriere}
                  {...form.register('locPrescriere', {
                    validate: (x) => x !== 'Nespecificat' || 'Alegeți cine a eliberat certificatul (e cerut în D112).',
                  })}
                >
                  {locuri.map(([loc, text]) => <option key={loc} value={loc}>{text}</option>)}
                </Alegere>
              </Camp>
              <Camp id="dataCertificat" eticheta="Data eliberării" eroare={e.dataCertificat?.message} explicatie="Goală: prima zi a concediului.">
                <InputData id="dataCertificat" className="h-9" aria-invalid={!!e.dataCertificat} {...form.register('dataCertificat', { validate: esteData })} />
              </Camp>
              {cere.cnpCopil && (
                <Camp id="cnpCopil" eticheta="CNP-ul copilului" eroare={e.cnpCopil?.message}>
                  <Input id="cnpCopil" className="cifre h-9" inputMode="numeric" maxLength={13} autoComplete="off" aria-invalid={!!e.cnpCopil}
                    {...form.register('cnpCopil', { required: 'Scrieți CNP-ul copilului.' })} />
                </Camp>
              )}
              {cere.codUrgenta && (
                <Camp id="codUrgenta" eticheta="Codul de urgență" eroare={e.codUrgenta?.message}>
                  <Input id="codUrgenta" className="h-9" autoComplete="off" aria-invalid={!!e.codUrgenta}
                    {...form.register('codUrgenta', { required: 'Scrieți codul de urgență medico-chirurgicală.' })} />
                </Camp>
              )}
              {cere.codBoalaContagioasa && (
                <Camp id="codBoalaContagioasa" eticheta="Codul bolii (grupa A)" eroare={e.codBoalaContagioasa?.message}>
                  <Input id="codBoalaContagioasa" className="h-9" autoComplete="off" aria-invalid={!!e.codBoalaContagioasa}
                    {...form.register('codBoalaContagioasa', { required: 'Scrieți codul bolii infectocontagioase.' })} />
                </Camp>
              )}
              <Camp
                id="continuare"
                eticheta="În continuarea altui certificat"
                eroare={e.continuare?.message}
                explicatie="Singur: da, dacă un certificat cu același diagnostic se termină în ziua dinainte."
                lat
              >
                <Alegere id="continuare" aria-invalid={!!e.continuare} {...form.register('continuare')}>
                  <option value="">Se stabilește singur</option>
                  <option value="da">Da</option>
                  <option value="afara">Da, al unui certificat care nu e în program</option>
                  <option value="nu">Nu, e certificat inițial</option>
                </Alegere>
              </Camp>
              {v.continuare === 'afara' && (
                <>
                  <p className="text-sm text-muted-foreground sm:col-span-full">
                    Certificatul inițial e de la alt angajator sau de dinainte de acest program: scrieți datele lui.
                  </p>
                  <Camp id="seriaInitial" eticheta="Seria certificatului inițial" eroare={e.seriaInitial?.message}>
                    <Input id="seriaInitial" className="h-9 uppercase" autoComplete="off" aria-invalid={!!e.seriaInitial}
                      {...form.register('seriaInitial', { required: 'Scrieți seria certificatului inițial.' })} />
                  </Camp>
                  <Camp id="numarInitial" eticheta="Numărul certificatului inițial" eroare={e.numarInitial?.message}>
                    <Input id="numarInitial" className="cifre h-9" inputMode="numeric" autoComplete="off" aria-invalid={!!e.numarInitial}
                      {...form.register('numarInitial', { required: 'Scrieți numărul certificatului inițial.' })} />
                  </Camp>
                  <Camp id="dataInceputInitial" eticheta="Prima zi a certificatului inițial" eroare={e.dataInceputInitial?.message}
                    explicatie="Zilele de atunci până acum se adună la zilele de concediu.">
                    <InputData id="dataInceputInitial" className="h-9" aria-invalid={!!e.dataInceputInitial}
                      {...form.register('dataInceputInitial', { required: 'Scrieți prima zi a certificatului inițial.', validate: esteData })} />
                  </Camp>
                </>
              )}
            </GrilaCampuri>
          </fieldset>

          <fieldset className="space-y-3">
            <legend className="mb-2 text-sm font-medium">Plata</legend>
            <GrilaCampuri ingusta>
              <Camp
                id="motivPlataPrimaZi"
                eticheta="Prima zi de concediu"
                explicatie={scutit
                  ? 'Codul acesta e exceptat de lege: prima zi se plătește întotdeauna.'
                  : 'Contează doar la certificatul inițial. Se propune singur după datele certificatului.'}
                lat
              >
                <Alegere id="motivPlataPrimaZi" {...form.register('motivPlataPrimaZi')}>
                  {motive.map(([m, text]) => <option key={m} value={m}>{text}</option>)}
                </Alegere>
              </Camp>
              <div className="flex items-end sm:col-span-2">
                <Bifa id="bazaManuala" text="Scriu baza de calcul de mână (din adeverință)" {...form.register('bazaManuala')} />
              </div>
              {v.bazaManuala && (
                <>
                  <Camp id="bazaCalcul" eticheta="Baza de calcul (lei)" eroare={e.bazaCalcul?.message} explicatie="Suma veniturilor din adeverință.">
                    <Input id="bazaCalcul" className="cifre h-9" inputMode="decimal" aria-invalid={!!e.bazaCalcul}
                      {...form.register('bazaCalcul', { required: 'Scrieți baza de calcul.', validate: esteNumar })} />
                  </Camp>
                  <Camp id="zileBazaCalcul" eticheta="Zilele bazei de calcul" eroare={e.zileBazaCalcul?.message}>
                    <Input id="zileBazaCalcul" className="cifre h-9" inputMode="numeric" aria-invalid={!!e.zileBazaCalcul}
                      {...form.register('zileBazaCalcul', { required: 'Scrieți numărul de zile al bazei.', validate: esteNumar })} />
                  </Camp>
                </>
              )}
              <div className="flex items-end sm:col-span-2">
                <Bifa id="diferenta" text="Plătesc cu el și o diferență pentru luna trecută" {...form.register('diferenta')} />
              </div>
              {v.diferenta && (
                <>
                  <Camp id="diferentaUnitate" eticheta="Diferența de la spital (lei)" eroare={e.diferentaUnitate?.message}
                    explicatie="De exemplu, procentul a crescut la continuare. Se declară pe acest certificat în D112.">
                    <Input id="diferentaUnitate" className="cifre h-9" inputMode="numeric" placeholder="0" aria-invalid={!!e.diferentaUnitate}
                      {...form.register('diferentaUnitate', { validate: esteNumar })} />
                  </Camp>
                  <Camp id="diferentaAsigurari" eticheta="Diferența din FNUASS (lei)" eroare={e.diferentaAsigurari?.message}>
                    <Input id="diferentaAsigurari" className="cifre h-9" inputMode="numeric" placeholder="0" aria-invalid={!!e.diferentaAsigurari}
                      {...form.register('diferentaAsigurari', { validate: esteNumar })} />
                  </Camp>
                </>
              )}
            </GrilaCampuri>
          </fieldset>

          <AlteDate form={form} deschis={alteDeschise} schimba={setAlteDeschise} spitalizare={v.prescris === 'spitalizare'} />
        </div>

        <Previzualizare marca={l.marca} id={rand?.id} v={v} nom={nom} rand={rand} />
      </div>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text={rand ? 'Salvează certificatul' : 'Adaugă certificatul'} />
    </form>
  )
}

/** Datele de pe certificat care contează doar pentru declarații (închise de obicei, ca formularul să rămână scurt). */
function AlteDate({ form, deschis, schimba, spitalizare }: {
  form: UseFormReturn<Valori>
  deschis: boolean
  schimba: (d: boolean) => void
  spitalizare: boolean
}) {
  const e = form.formState.errors
  return (
    <details
      open={deschis}
      onToggle={(ev) => schimba(ev.currentTarget.open)}
      className="border-t pt-4"
    >
      <summary className="cursor-pointer rounded-sm text-sm font-medium outline-none focus-visible:ring-3 focus-visible:ring-ring/50">
        Alte date de pe certificat (pentru declarații)
      </summary>
      <div className="mt-4">
        <GrilaCampuri ingusta>
          <Camp id="prescris" eticheta="Prescris în" eroare={e.prescris?.message}>
            <Alegere id="prescris" {...form.register('prescris')}>
              <option value="">Nu e trecut</option>
              <option value="ambulatoriu">Ambulatoriu</option>
              <option value="spitalizare">Spitalizare</option>
            </Alegere>
          </Camp>
          {spitalizare && (
            <Camp id="sectieSpital" eticheta="Secția spitalului">
              <Input id="sectieSpital" className="h-9" {...form.register('sectieSpital')} />
            </Camp>
          )}
          <Camp id="numeMedic" eticheta="Medicul">
            <Input id="numeMedic" className="h-9" {...form.register('numeMedic')} />
          </Camp>
          <Camp id="nrAvizMedicExpert" eticheta="Avizul medicului expert" explicatie="Numărul, dacă există.">
            <Input id="nrAvizMedicExpert" className="h-9" {...form.register('nrAvizMedicExpert')} />
          </Camp>
          <div className="space-y-1 sm:col-span-2 2xl:col-span-4">
            <Bifa id="urgenta" text="Urgență" {...form.register('urgenta')} />
            <Bifa id="programNationalSanatate" text="Bolnav dintr-un program național de sănătate" {...form.register('programNationalSanatate')} />
            <Bifa id="itmDsp" text="Avizat de ITM sau DSP" {...form.register('itmDsp')} />
          </div>
        </GrilaCampuri>
      </div>
    </details>
  )
}

/** Valoarea după ce n-a mai fost schimbată o vreme (calculul nu se cere la fiecare tastă). */
function useAmanat<T>(valoare: T, ms: number): T {
  const [amanata, setAmanata] = useState(valoare)
  useEffect(() => {
    const t = setTimeout(() => setAmanata(valoare), ms)
    return () => clearTimeout(t)
  }, [valoare, ms])
  return amanata
}

/** Ce rezultă din certificat, recalculat pe măsură ce se completează (nu se salvează nimic). */
function Previzualizare({ marca, id, v, nom, rand }: { marca: number; id?: number; v: Valori; nom: Nomenclatoare; rand?: ConcediuMedical }) {
  const date = corp(v, nom)
  const gata = date.tipConcediuMedicalId > 0 && /^\d{4}-\d{2}-\d{2}$/.test(date.deLa) && /^\d{4}-\d{2}-\d{2}$/.test(date.panaLa)
  const cerere = useAmanat(gata ? JSON.stringify(date) : null, 400)
  const calcul = useQuery({
    queryKey: ['calcul-concediu-medical', marca, id, cerere],
    queryFn: () =>
      api.post<CalculConcediuMedical>(`/api/spital/angajati/${marca}/concedii-medicale/calcul${id ? `?id=${id}` : ''}`, JSON.parse(cerere!)),
    enabled: cerere !== null,
    placeholderData: keepPreviousData,
    retry: false,
  })

  let continut
  if (!gata) {
    continut = <p className="text-muted-foreground">Alegeți codul și scrieți perioada; calculul apare aici.</p>
  } else if (calcul.isError) {
    const err = calcul.error
    const mesaje = err instanceof EroareApi && Object.keys(err.campuri).length > 0 ? Object.values(err.campuri).flat() : [err.message]
    continut = (
      <div className="space-y-2">
        <p className="font-medium">Încă nu se poate calcula:</p>
        <ul className="list-disc space-y-1 pl-5 text-muted-foreground">{mesaje.map((m) => <li key={m}>{m}</li>)}</ul>
      </div>
    )
  } else if (!calcul.data) {
    continut = <p className="text-muted-foreground">Se calculează…</p>
  } else {
    const k = calcul.data
    const bazaSchimbata = rand && (rand.bazaCalcul !== k.bazaCalcul || rand.zileBazaCalcul !== k.zileBazaCalcul)
    continut = (
      <div className="space-y-3">
        <dl className="space-y-2">
          <Rand eticheta="Zile">
            {k.zileCalendaristice} calendaristice, {k.zileLucratoare} lucrătoare
          </Rand>
          <Rand eticheta="Certificatul">
            {k.continuare
              ? `în continuarea certificatului ${k.seriaInitial} nr. ${k.numarInitial} (${k.zileAnterioare} zile înainte)`
              : 'inițial'}
          </Rand>
          <Rand eticheta="Baza de calcul">
            {formatLei(k.bazaCalcul)} lei pe {k.zileBazaCalcul} zile
            <span className="block text-muted-foreground">
              {k.continuare
                ? 'ca la certificatul inițial'
                : k.bazaDinIstoric
                  ? `din veniturile ultimelor ${k.luniCerute} luni`
                  : 'scrisă de mână'}
            </span>
          </Rand>
          <Rand eticheta="Media zilnică">{formatLei(k.medieZilnica)} lei</Rand>
          <Rand eticheta="Procentul">{formatLei(k.procent)}%</Rand>
          <Rand eticheta="Indemnizația pe zi" mare>{formatLei(k.indemnizatieZilnica)} lei</Rand>
        </dl>
        {bazaSchimbata && (
          <p className="text-muted-foreground">
            Pe certificatul salvat baza era {formatLei(rand.bazaCalcul)} lei pe {rand.zileBazaCalcul} zile.
          </p>
        )}
        {k.observatii.map((o) => <p key={o} className="text-muted-foreground">{o}</p>)}
        <p className="text-muted-foreground">Cât plătește spitalul și cât bugetul se vede după calculul lunii.</p>
      </div>
    )
  }

  return (
    <aside aria-label="Calculul indemnizației" aria-live="polite" className="space-y-3 border-t pt-4 text-sm xl:border-t-0 xl:border-l xl:pt-0 xl:pl-6">
      <h4 className="font-medium">Calculul indemnizației</h4>
      <div className={calcul.isFetching && calcul.data ? 'opacity-60 transition-opacity' : 'transition-opacity'}>{continut}</div>
    </aside>
  )
}

function Rand({ eticheta, mare, children }: { eticheta: string; mare?: boolean; children: ReactNode }) {
  return (
    <div className="flex items-baseline justify-between gap-3">
      <dt className="text-muted-foreground">{eticheta}</dt>
      <dd className={mare ? 'cifre text-right text-base font-medium' : 'cifre text-right'}>{children}</dd>
    </div>
  )
}
