import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { InputData } from '@/components/data'
import { ButoaneFormular, Camp, GrilaCampuri, ProblemeFormular } from '@/components/formular'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { api } from '@/lib/api'
import { type CertificatD112, type DateDeclarareCertificat, useCertificateD112 } from '@/lib/d112'
import { esteData } from '@/lib/data'
import { formatData } from '@/lib/format'
import { sauNull, useTrimitere } from '@/lib/formular'

/**
 * Certificatele medicale plătite în lună, cu datele care se declară în D112 (secțiunea D). Seria, numărul, data
 * acordării și codurile se pot corecta și într-o lună închisă, pentru rectificativă: banii nu se schimbă.
 */
export function CertificateD112({ luna, poateModifica }: { luna: string; poateModifica: boolean }) {
  const lista = useCertificateD112(luna, true)
  const [deschis, setDeschis] = useState<number | null>(null)

  if (lista.error) return <p className="text-destructive">{lista.error.message}</p>
  if (!lista.data) return <Skeleton className="h-24 max-w-3xl" />
  if (lista.data.length === 0) return null

  return (
    <section aria-labelledby="certificate" className="max-w-4xl space-y-3 border-t pt-6">
      <h2 id="certificate" className="text-xl">Certificatele medicale declarate</h2>
      <p className="text-sm text-muted-foreground">
        O serie, un număr sau un cod greșit se corectează aici, și într-o lună închisă; apoi se descarcă rectificativa.
        Zilele și sumele se schimbă doar în luna de lucru.
      </p>
      <Table containerClassName="rounded-lg border" aria-label="Certificatele medicale ale lunii">
        <TableHeader>
          <TableRow className="hover:bg-transparent">
            <TableHead className="w-20">Marca</TableHead>
            <TableHead>Nume</TableHead>
            <TableHead>Certificatul</TableHead>
            <TableHead>Perioada</TableHead>
            <TableHead>Diagnostic</TableHead>
            {poateModifica && <TableHead className="w-28"><span className="sr-only">Corectare</span></TableHead>}
          </TableRow>
        </TableHeader>
        <TableBody>
          {lista.data.map((c) => (
            <Rand key={c.id} c={c} poateModifica={poateModifica} deschis={deschis === c.id}
              deschide={() => setDeschis(c.id)} inchide={() => setDeschis(null)} />
          ))}
        </TableBody>
      </Table>
    </section>
  )
}

function Rand({ c, poateModifica, deschis, deschide, inchide }: {
  c: CertificatD112
  poateModifica: boolean
  deschis: boolean
  deschide: () => void
  inchide: () => void
}) {
  return (
    <>
      <TableRow>
        <TableCell className="cifre">{c.marca}</TableCell>
        <TableCell>{c.nume}</TableCell>
        <TableCell className="whitespace-normal">
          <span className="cifre">{c.seria} {c.numar}</span>
          <span className="text-muted-foreground">, cod {c.codIndemnizatie}{c.continuare ? ', în continuare' : ''}</span>
        </TableCell>
        <TableCell className="cifre">{formatData(c.deLa)} – {formatData(c.panaLa)}</TableCell>
        <TableCell className="cifre">{c.codDiagnostic}</TableCell>
        {poateModifica && (
          <TableCell className="text-right">
            {!deschis && (
              <Button variant="outline" className="h-8" onClick={deschide} aria-label={`Corectează certificatul ${c.seria} ${c.numar}`}>
                Corectează
              </Button>
            )}
          </TableCell>
        )}
      </TableRow>
      {deschis && (
        <TableRow className="hover:bg-transparent">
          <TableCell colSpan={6} className="whitespace-normal bg-muted/40 p-4">
            <Formular c={c} gata={inchide} />
          </TableCell>
        </TableRow>
      )}
    </>
  )
}

type Valori = Omit<DateDeclarareCertificat, 'dataCertificat' | 'dataInceputInitial'> & { dataCertificat: string; dataInceputInitial: string }

function Formular({ c, gata }: { c: CertificatD112; gata: () => void }) {
  const form = useForm<Valori>({
    defaultValues: {
      seria: c.seria,
      numar: c.numar,
      dataCertificat: c.dataCertificat ?? '',
      cnpCopil: c.cnpCopil,
      codDiagnostic: c.codDiagnostic,
      codUrgenta: c.codUrgenta,
      codBoalaContagioasa: c.codBoalaContagioasa,
      nrAvizMedicExpert: c.nrAvizMedicExpert,
      dataInceputInitial: c.dataInceputInitial ?? '',
    },
  })
  const { trimite, seSalveaza, probleme } = useTrimitere(
    form,
    (v) => api.put<CertificatD112>(`/api/spital/luna/certificate-d112/${c.id}`, {
      ...v,
      dataCertificat: sauNull(v.dataCertificat),
      dataInceputInitial: c.cereDataInitial ? sauNull(v.dataInceputInitial) : null,
    }),
    { deReincarcat: [['certificate-d112'], ['d112']], confirmare: 'Certificatul a fost corectat.', dupa: gata },
  )
  const e = form.formState.errors

  return (
    <form className="space-y-4" onSubmit={trimite} noValidate aria-label={`Corectarea certificatului ${c.seria} ${c.numar}`}>
      <ProblemeFormular probleme={probleme} />
      <GrilaCampuri>
        <Camp id="seria" eticheta="Seria" eroare={e.seria?.message}>
          <Input id="seria" autoFocus className="h-9 uppercase" autoComplete="off" aria-invalid={!!e.seria}
            {...form.register('seria', { required: 'Scrieți seria certificatului.' })} />
        </Camp>
        <Camp id="numar" eticheta="Numărul" eroare={e.numar?.message}>
          <Input id="numar" className="cifre h-9" inputMode="numeric" autoComplete="off" aria-invalid={!!e.numar}
            {...form.register('numar', { required: 'Scrieți numărul certificatului.' })} />
        </Camp>
        {!c.continuare && (
          <Camp id="dataCertificat" eticheta="Data acordării" eroare={e.dataCertificat?.message}
            explicatie="O dată care ar schimba procentul indemnizației nu se primește aici.">
            <InputData id="dataCertificat" className="h-9" aria-invalid={!!e.dataCertificat}
              {...form.register('dataCertificat', { validate: (x) => !x || esteData(x) })} />
          </Camp>
        )}
        {c.cereDataInitial && (
          <Camp id="dataInceputInitial" eticheta={`Prima zi a certificatului inițial ${c.seriaInitial} ${c.numarInitial}`}
            eroare={e.dataInceputInitial?.message} explicatie="Certificatul inițial nu e în program; D112 cere data lui de început." lat>
            <InputData id="dataInceputInitial" className="h-9" aria-invalid={!!e.dataInceputInitial}
              {...form.register('dataInceputInitial', { required: 'Scrieți prima zi a certificatului inițial.', validate: esteData })} />
          </Camp>
        )}
        <Camp id="codDiagnostic" eticheta="Codul de diagnostic" eroare={e.codDiagnostic?.message}>
          <Input id="codDiagnostic" className="h-9 uppercase" autoComplete="off" aria-invalid={!!e.codDiagnostic} {...form.register('codDiagnostic')} />
        </Camp>
        {(c.cereCnpCopil || c.cnpCopil) && (
          <Camp id="cnpCopil" eticheta="CNP-ul copilului" eroare={e.cnpCopil?.message}>
            <Input id="cnpCopil" className="cifre h-9" inputMode="numeric" autoComplete="off" aria-invalid={!!e.cnpCopil} {...form.register('cnpCopil')} />
          </Camp>
        )}
        {(c.cereCodUrgenta || c.codUrgenta) && (
          <Camp id="codUrgenta" eticheta="Codul de urgență" eroare={e.codUrgenta?.message}>
            <Input id="codUrgenta" className="h-9" autoComplete="off" aria-invalid={!!e.codUrgenta} {...form.register('codUrgenta')} />
          </Camp>
        )}
        {(c.cereCodBoalaContagioasa || c.codBoalaContagioasa) && (
          <Camp id="codBoalaContagioasa" eticheta="Codul bolii infectocontagioase" eroare={e.codBoalaContagioasa?.message}>
            <Input id="codBoalaContagioasa" className="h-9" autoComplete="off" aria-invalid={!!e.codBoalaContagioasa} {...form.register('codBoalaContagioasa')} />
          </Camp>
        )}
        <Camp id="nrAvizMedicExpert" eticheta="Avizul medicului expert" eroare={e.nrAvizMedicExpert?.message}>
          <Input id="nrAvizMedicExpert" className="h-9" autoComplete="off" aria-invalid={!!e.nrAvizMedicExpert} {...form.register('nrAvizMedicExpert')} />
        </Camp>
      </GrilaCampuri>
      <ButoaneFormular seSalveaza={seSalveaza} laRenunta={gata} />
    </form>
  )
}
