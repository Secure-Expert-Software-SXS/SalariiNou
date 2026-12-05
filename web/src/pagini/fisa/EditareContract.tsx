import { useForm } from 'react-hook-form'
import { Alegere, Bifa, ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { sauNull, numar, useTrimitere } from '@/lib/formular'
import { Input } from '@/components/ui/input'
import { type Contract, type FelContract, type Nomenclatoare, cheiAngajat, numeFelContract } from '@/lib/angajati'
import { api } from '@/lib/api'

interface Valori {
  nrContract: string
  fel: FelContract
  locDeMuncaPrincipal: string
  temporar: string
  sursaFinantare: string
  casaAsigurari: string
  bancaId: string
  contBancar: string
  sindicatId: string
  faraImpozit: boolean
  faraBonuri: boolean
}

/** Modificarea datelor contractului care nu țin de o perioadă (banca, contul, sindicatul, scutirile...). */
export function EditareContract({ marca, c, nom, gata }: { marca: number; c: Contract; nom?: Nomenclatoare; gata: () => void }) {
  const form = useForm<Valori>({
    defaultValues: {
      nrContract: c.nrContract ? String(c.nrContract) : '',
      fel: c.fel,
      locDeMuncaPrincipal: c.locDeMuncaPrincipal ? 'da' : 'nu',
      temporar: c.temporar ? 'da' : 'nu',
      sursaFinantare: c.sursaFinantare,
      casaAsigurari: c.casaAsigurari,
      bancaId: c.bancaId ? String(c.bancaId) : '',
      contBancar: c.contBancar,
      sindicatId: c.sindicatId ? String(c.sindicatId) : '',
      faraImpozit: c.faraImpozit,
      faraBonuri: c.faraBonuri,
    },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) =>
      api.put(`/api/spital/angajati/${marca}/contract`, {
        nrContract: numar(v.nrContract),
        fel: v.fel,
        locDeMuncaPrincipal: v.locDeMuncaPrincipal === 'da',
        temporar: v.temporar === 'da',
        sursaFinantare: sauNull(v.sursaFinantare),
        casaAsigurari: sauNull(v.casaAsigurari),
        bancaId: v.bancaId ? Number(v.bancaId) : null,
        contBancar: sauNull(v.contBancar),
        sindicatId: v.sindicatId ? Number(v.sindicatId) : null,
        faraImpozit: v.faraImpozit,
        faraBonuri: v.faraBonuri,
      }),
    { deReincarcat: cheiAngajat(marca), dupa: gata },
  )
  const e = form.formState.errors

  return (
    <form className="space-y-5" onSubmit={trimite} noValidate>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="nrContract" eticheta="Număr contract" eroare={e.nrContract?.message}>
          <Input id="nrContract" className="cifre h-9" inputMode="numeric" aria-invalid={!!e.nrContract} {...form.register('nrContract')} />
        </Camp>
        <Camp id="fel" eticheta="Fel" eroare={e.fel?.message}>
          <Alegere id="fel" {...form.register('fel')}>
            {Object.entries(numeFelContract).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
          </Alegere>
        </Camp>
        <Camp id="locDeMuncaPrincipal" eticheta="Loc de muncă" explicatie="Deducerea personală se dă doar la locul principal.">
          <Alegere id="locDeMuncaPrincipal" {...form.register('locDeMuncaPrincipal')}>
            <option value="da">Principal</option>
            <option value="nu">Secundar (cumul)</option>
          </Alegere>
        </Camp>
        <Camp id="temporar" eticheta="Durata">
          <Alegere id="temporar" {...form.register('temporar')}>
            <option value="nu">Nedeterminată</option>
            <option value="da">Determinată</option>
          </Alegere>
        </Camp>
        <Camp id="bancaId" eticheta="Banca" eroare={e.bancaId?.message}>
          <Alegere id="bancaId" aria-invalid={!!e.bancaId} {...form.register('bancaId')}>
            <option value="">Fără bancă (plată în numerar)</option>
            {nom?.banci.map((b) => <option key={b.id} value={b.id}>{b.nume}</option>)}
          </Alegere>
        </Camp>
        <Camp id="contBancar" eticheta="Cont (IBAN) sau card" eroare={e.contBancar?.message} lat>
          <Input id="contBancar" className="cifre h-9" aria-invalid={!!e.contBancar} {...form.register('contBancar')} />
        </Camp>
        <Camp id="sindicatId" eticheta="Sindicat" eroare={e.sindicatId?.message}>
          <Alegere id="sindicatId" aria-invalid={!!e.sindicatId} {...form.register('sindicatId')}>
            <option value="">Nu e membru</option>
            {nom?.sindicate.map((s) => <option key={s.id} value={s.id}>{s.denumire}</option>)}
          </Alegere>
        </Camp>
        <Camp id="sursaFinantare" eticheta="Sursa de finanțare">
          <Input id="sursaFinantare" className="h-9" {...form.register('sursaFinantare')} />
        </Camp>
        <Camp id="casaAsigurari" eticheta="Casa de asigurări">
          <Input id="casaAsigurari" className="h-9" {...form.register('casaAsigurari')} />
        </Camp>
        <div className="flex flex-col justify-end sm:col-span-2">
          <Bifa id="faraImpozit" text="Scutit de impozit" {...form.register('faraImpozit')} />
          <Bifa id="faraBonuri" text="Fără bonuri (tichete)" {...form.register('faraBonuri')} />
        </div>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} />
    </form>
  )
}
