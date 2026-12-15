import { Download } from 'lucide-react'
import { type ReactNode, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Alegere, Camp } from '@/components/formular'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { numeFormatFisierBanca } from '@/lib/angajati'
import { poateDescarcaDeclaratii } from '@/lib/d112'
import { formatDataOra, formatLei, numeLuna } from '@/lib/format'
import { type BancaPlata, cuSursa, descarcaFisierBanca, usePlataCard } from '@/lib/plataCard'
import { useEu } from '@/lib/sesiune'
import { InputData } from '@/components/data'

const legatura = 'font-medium text-primary underline-offset-4 hover:underline'
const BANCI = '/nomenclatoare?lista=banci'

/** Ziua de azi, „2026-12-07” (data plății nu poate fi în trecut). */
function azi() {
  const d = new Date()
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`
}

/**
 * Plata salariilor pe card a unei luni calculate: sumele pe bănci (banca se recunoaște din IBAN), cine nu intră în
 * niciun fișier și fișierul fiecărei bănci: lista Excel sau fișierul de salarii BCR. Luna stă în adresă (?luna=2026-09),
 * la fel sursa de finanțare (?sursa=…), când fiecare sursă se plătește din alt cont.
 */
export function PlataCard() {
  const [parametri, setParametri] = useSearchParams()
  const aleasa = parametri.get('luna')
  const luna = aleasa && /^\d{4}-\d{2}$/.test(aleasa) ? `${aleasa}-01` : undefined
  const sursaAleasa = parametri.get('sursa') || undefined
  const plata = usePlataCard(luna, sursaAleasa)
  const poateDescarca = poateDescarcaDeclaratii(useEu().data)

  if (plata.error) {
    return (
      <Ecran>
        <p className="text-destructive">{plata.error.message}</p>
        {luna || sursaAleasa ? (
          <Link to="/plata-card" className={buttonVariants({ variant: 'outline', className: 'h-9' })}>Ultima lună calculată, toate sursele</Link>
        ) : (
          <Button variant="outline" className="h-9" onClick={() => window.location.reload()}>Încearcă din nou</Button>
        )}
      </Ecran>
    )
  }
  if (!plata.data) {
    return (
      <Ecran>
        <div className="space-y-4" aria-busy="true" aria-label="Se pregătește plata pe card">
          <Skeleton className="h-10 w-72" />
          <Skeleton className="h-48 max-w-4xl" />
        </div>
      </Ecran>
    )
  }

  const p = plata.data
  if (!p.luna) {
    return (
      <Ecran>
        <p className="text-muted-foreground">Plata pe card se face pentru o lună calculată. Nicio lună nu e calculată încă.</p>
        <Link to="/calcul" className={buttonVariants({ className: 'h-9' })}>Calculul lunii</Link>
      </Ecran>
    )
  }

  const luna0 = p.luna
  const inFisiere = p.banci.reduce((s, b) => s + b.total, 0)
  const persoane = p.banci.reduce((s, b) => s + b.persoane, 0)
  const bcr = p.banci.filter((b) => b.format === 'Bcr')

  return (
    <Ecran subtitlu={numeLuna(luna0)}>
      <div className="flex flex-wrap items-end gap-4">
        <Camp id="luna" eticheta="Luna">
          <Alegere id="luna" className="w-48" value={luna0} onChange={(e) => setParametri({ luna: e.target.value.slice(0, 7) }, { replace: true })}>
            {p.luniCalculate.map((l) => <option key={l} value={l}>{numeLuna(l)}</option>)}
          </Alegere>
        </Camp>
        {(p.surse.length > 1 || p.sursa) && (
          <Camp id="sursa" eticheta="Sursa de finanțare">
            <Alegere
              id="sursa"
              className="w-64"
              value={p.sursa ?? ''}
              onChange={(e) => setParametri({ luna: luna0.slice(0, 7), ...(e.target.value ? { sursa: e.target.value } : {}) }, { replace: true })}
            >
              <option value="">Toate sursele</option>
              {p.surse.map((s) => <option key={s} value={s}>{s}</option>)}
            </Alegere>
          </Camp>
        )}
        {p.dataCalcul && (
          <p className="pb-2 text-sm text-muted-foreground">
            Din calculul făcut pe <span className="cifre">{formatDataOra(p.dataCalcul)}</span> (aceleași sume ca în statul de plată).
          </p>
        )}
      </div>

      {p.avertisment && (
        <Alert variant="destructive" className="max-w-4xl">
          <AlertDescription>
            {p.avertisment} <Link to="/calcul" className={legatura}>Calculul lunii</Link>
          </AlertDescription>
        </Alert>
      )}

      <section aria-labelledby="banci" className="max-w-4xl space-y-3">
        <h2 id="banci" className="text-xl">Pe bănci</h2>
        <p>
          Pe card, în statul de plată{p.sursa ? `, din sursa „${p.sursa}”` : ''}: <span className="cifre font-medium">{formatLei(p.totalCard)} lei</span>.
          {' '}În fișierele de mai jos: <span className="cifre font-medium">{formatLei(inFisiere)} lei</span>, {persoane === 1 ? 'o persoană' : `${persoane} persoane`}.
        </p>
        {p.banci.length === 0 ? (
          <p className="text-muted-foreground">În această lună nu se plătește nimic pe card.</p>
        ) : (
          <Table containerClassName="rounded-lg border" aria-label="Plata pe card, pe bănci">
            <TableHeader>
              <TableRow className="hover:bg-transparent">
                <TableHead>Banca</TableHead>
                <TableHead>Fișierul</TableHead>
                <TableHead className="text-right">Persoane</TableHead>
                <TableHead className="text-right">Suma</TableHead>
                <TableHead><span className="sr-only">Descărcare</span></TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {p.banci.map((b) => (
                <TableRow key={b.bancaId}>
                  <TableCell className="font-medium">{b.banca}</TableCell>
                  <TableCell>{numeFormatFisierBanca[b.format]}</TableCell>
                  <TableCell className="cifre text-right">{b.persoane}</TableCell>
                  <TableCell className="cifre text-right">{formatLei(b.total)}</TableCell>
                  <TableCell className="text-right">
                    {poateDescarca && <DescarcaLista luna={luna0} banca={b} sursa={p.sursa} />}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
            <TableFooter>
              <TableRow>
                <TableCell colSpan={2} className="font-semibold">Total</TableCell>
                <TableCell className="cifre text-right font-semibold">{persoane}</TableCell>
                <TableCell className="cifre text-right font-semibold">{formatLei(inFisiere)}</TableCell>
                <TableCell />
              </TableRow>
            </TableFooter>
          </Table>
        )}
        {!poateDescarca && <p className="text-sm text-muted-foreground">Fișierele pentru bănci le descarcă salarizarea sau contabilitatea.</p>}
      </section>

      {p.probleme.length > 0 && (
        <section aria-labelledby="probleme" className="max-w-4xl space-y-2">
          <h2 id="probleme" className="text-xl">Nu intră în niciun fișier</h2>
          <ul className="list-disc space-y-1.5 pl-5">
            {p.probleme.map((x) => (
              <li key={x.marca}>
                <span className="font-medium">Marca {x.marca}, {x.nume}</span>: {x.mesaj}{' '}
                {x.mesaj.includes('Nomenclatoare') ? (
                  <Link to={BANCI} className={legatura}>Băncile</Link>
                ) : (
                  <Link to={`/angajati/${x.marca}`} className={legatura}>Fișa angajatului</Link>
                )}
              </li>
            ))}
          </ul>
          <p className="text-sm text-muted-foreground">
            După corectarea contului în fișă, calculați luna din nou: altfel plata nu se potrivește cu statul de plată.
          </p>
        </section>
      )}

      {bcr.map((b) => (
        <FisierBcr key={b.bancaId} luna={luna0} banca={b} sursa={p.sursa} detaliiImplicite={p.detaliiImplicite} poateDescarca={poateDescarca} />
      ))}
    </Ecran>
  )
}

function DescarcaLista({ luna, banca, sursa }: { luna: string; banca: BancaPlata; sursa: string | null }) {
  const [eroare, setEroare] = useState<string | null>(null)
  const [lucreaza, setLucreaza] = useState(false)
  return (
    <div className="inline-flex flex-col items-end gap-1">
      <Button variant="outline" size="sm" disabled={lucreaza} aria-label={`Descarcă lista Excel pentru ${banca.banca}`}
        onClick={async () => {
          setEroare(null)
          setLucreaza(true)
          try {
            await descarcaFisierBanca(`/api/spital/plata-card/lista?luna=${luna}&banca=${banca.bancaId}${cuSursa(sursa)}`)
          } catch (e) {
            setEroare(e instanceof Error ? e.message : 'Fișierul nu s-a putut face.')
          } finally {
            setLucreaza(false)
          }
        }}>
        <Download />
        Lista Excel
      </Button>
      {eroare && <span className="text-sm text-destructive">{eroare}</span>}
    </div>
  )
}

/** Fișierul de salarii BCR: data plății și textul plății, apoi descărcarea (doar fără probleme la bancă). */
function FisierBcr({ luna, banca, sursa, detaliiImplicite, poateDescarca }: { luna: string; banca: BancaPlata; sursa: string | null; detaliiImplicite: string; poateDescarca: boolean }) {
  const [data, setData] = useState(azi())
  const [detalii, setDetalii] = useState(detaliiImplicite)
  const [eroare, setEroare] = useState<string | null>(null)
  const [lucreaza, setLucreaza] = useState(false)
  const id = `bcr-${banca.bancaId}`
  return (
    <section aria-labelledby={id} className="max-w-4xl space-y-3 border-t pt-6">
      <h2 id={id} className="text-xl">Fișierul de salarii pentru {banca.banca}</h2>
      {banca.probleme.length > 0 ? (
        <ul className="list-disc space-y-1 pl-5 text-destructive">
          {banca.probleme.map((x) => (
            <li key={x}>{x} {x.includes('Nomenclatoare') && <Link to={BANCI} className={legatura}>Băncile</Link>}</li>
          ))}
        </ul>
      ) : (
        <p className="text-sm text-muted-foreground">
          Fișierul se încarcă în internet banking la „Plată salarii”; plata se face din contul spitalului trecut la bancă.
        </p>
      )}
      {poateDescarca && (
        <div className="flex flex-wrap items-end gap-4">
          <Camp id={`${id}-data`} eticheta="Data plății">
            <InputData id={`${id}-data`} className="cifre h-9 w-44" value={data} onChange={async (e) => setData(e.target.value)} />
          </Camp>
          <Camp id={`${id}-detalii`} eticheta="Textul plății">
            <Input id={`${id}-detalii`} className="h-9 w-72" maxLength={140} value={detalii} onChange={(e) => setDetalii(e.target.value)} />
          </Camp>
          <Button className="h-9" disabled={lucreaza || !banca.sePoateDescarca}
            onClick={async () => {
              setEroare(null)
              setLucreaza(true)
              try {
                await descarcaFisierBanca(`/api/spital/plata-card/bcr?luna=${luna}&banca=${banca.bancaId}&dataPlata=${data}&detalii=${encodeURIComponent(detalii)}${cuSursa(sursa)}`)
              } catch (e) {
                setEroare(e instanceof Error ? e.message : 'Fișierul nu s-a putut face.')
              } finally {
                setLucreaza(false)
              }
            }}>
            <Download />
            Descarcă fișierul BCR
          </Button>
        </div>
      )}
      {eroare && <p className="text-sm text-destructive">{eroare}</p>}
    </section>
  )
}

function Ecran({ subtitlu, children }: { subtitlu?: string; children: ReactNode }) {
  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header className="space-y-1">
        <h1 className="text-3xl">Plata pe card</h1>
        {subtitlu && <p className="text-muted-foreground first-letter:uppercase">{subtitlu}</p>}
      </header>
      {children}
    </div>
  )
}
