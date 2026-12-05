import { useForm, useWatch } from 'react-hook-form'
import { Alegere, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { numar, useTrimitere } from '@/lib/formular'
import { Input } from '@/components/ui/input'
import { type CategorieOug63, type FisaAngajat, type Nomenclatoare, cheiAngajat, numeCategorieOug63 } from '@/lib/angajati'
import { api } from '@/lib/api'
import { formatData } from '@/lib/format'

interface Valori {
  deLa: string
  functieId: string
  locMuncaId: string
  regimLucruId: string
  salariuTarifar: string
  categorieOug63: CategorieOug63 | ''
  specialitate: string
  grad: string
}

/**
 * Schimbarea încadrării sau a salariului de la o dată: perioada de dinainte se încheie singură în ziua precedentă.
 * Formularul pornește de la încadrarea și salariul de acum; se schimbă doar ce e nou.
 */
export function SchimbareIncadrare({ f, nom, lunaDeLucru, gata }: { f: FisaAngajat; nom?: Nomenclatoare; lunaDeLucru?: string; gata: () => void }) {
  const inc = f.incadrari.at(-1)
  const salariu = f.salarii.at(-1)
  const form = useForm<Valori>({
    defaultValues: {
      deLa: lunaDeLucru ?? '',
      functieId: inc?.functieId ? String(inc.functieId) : '',
      locMuncaId: inc?.locMuncaId ? String(inc.locMuncaId) : '',
      regimLucruId: inc?.regimLucruId ? String(inc.regimLucruId) : '',
      salariuTarifar: salariu ? String(salariu.valoare).replace('.', ',') : '',
      categorieOug63: inc?.categorieOug63 ?? '',
      specialitate: inc?.specialitate ?? '',
      grad: inc?.grad ?? '',
    },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) =>
      api.post(`/api/spital/angajati/${f.marca}/incadrari`, {
        deLa: v.deLa || null,
        incadrare: {
          functieId: Number(v.functieId) || 0,
          locMuncaId: Number(v.locMuncaId) || 0,
          regimLucruId: Number(v.regimLucruId) || 0,
          salariuTarifar: numar(v.salariuTarifar) ?? 0,
          categorieOug63: v.categorieOug63 || null,
          specialitate: v.specialitate,
          grad: v.grad,
        },
      }),
    { deReincarcat: cheiAngajat(f.marca), dupa: gata },
  )
  const e = form.formState.errors
  const functieAleasa = useWatch({ control: form.control, name: 'functieId' })
  const functie = nom?.functii.find((x) => String(x.id) === functieAleasa)

  return (
    <form className="space-y-5" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp
          id="deLa"
          eticheta="Se aplică de la"
          eroare={e.deLa?.message}
          explicatie={lunaDeLucru ? `Cel mai devreme ${formatData(lunaDeLucru)} (luna de lucru).` : undefined}
        >
          <Input id="deLa" type="date" className="h-9" aria-invalid={!!e.deLa} {...form.register('deLa')} />
        </Camp>
        <Camp id="salariuTarifar" eticheta="Salariul de încadrare (lei)" eroare={e.salariuTarifar?.message}>
          <Input id="salariuTarifar" className="cifre h-9" inputMode="decimal" aria-invalid={!!e.salariuTarifar} {...form.register('salariuTarifar')} />
        </Camp>
        <Camp id="functieId" eticheta="Funcția" eroare={e.functieId?.message} lat>
          <Alegere id="functieId" aria-invalid={!!e.functieId} {...form.register('functieId')}>
            <option value="">Alegeți funcția</option>
            {nom?.functii.map((x) => <option key={x.id} value={x.id}>{x.denumire}</option>)}
          </Alegere>
        </Camp>
        <Camp id="locMuncaId" eticheta="Locul de muncă" eroare={e.locMuncaId?.message} lat>
          <Alegere id="locMuncaId" aria-invalid={!!e.locMuncaId} {...form.register('locMuncaId')}>
            <option value="">Alegeți locul de muncă</option>
            {nom?.locuriMunca.map((x) => <option key={x.id} value={x.id}>{x.denumire}</option>)}
          </Alegere>
        </Camp>
        <Camp id="regimLucruId" eticheta="Programul de lucru" eroare={e.regimLucruId?.message} lat>
          <Alegere id="regimLucruId" aria-invalid={!!e.regimLucruId} {...form.register('regimLucruId')}>
            <option value="">Alegeți programul</option>
            {nom?.regimuriLucru.map((x) => <option key={x.id} value={x.id}>{x.denumire}</option>)}
          </Alegere>
        </Camp>
        <Camp
          id="categorieOug63"
          eticheta="Categoria OUG 63/2023"
          explicatie={functie ? `După funcție: ${numeCategorieOug63[functie.categorieOug63].toLowerCase()}.` : undefined}
          lat
        >
          <Alegere id="categorieOug63" {...form.register('categorieOug63')}>
            <option value="">După funcție</option>
            {Object.entries(numeCategorieOug63).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
          </Alegere>
        </Camp>
        <Camp id="grad" eticheta="Gradul profesional">
          <Input id="grad" className="h-9" placeholder="ex. principal" {...form.register('grad')} />
        </Camp>
        <Camp id="specialitate" eticheta="Specialitatea">
          <Input id="specialitate" className="h-9" {...form.register('specialitate')} />
        </Camp>
      </GrilaCampuri>
      <p className="max-w-prose text-sm text-muted-foreground">
        Încadrarea de dinainte se încheie singură în ziua precedentă. Dacă există deja o schimbare de la aceeași dată, ea se corectează.
      </p>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} text="Salvează schimbarea" />
    </form>
  )
}
