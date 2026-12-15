// Cererile către API. Interfața și API-ul sunt la aceeași adresă (în dezvoltare prin proxy-ul Vite), deci cookie-ul
// sesiunii merge singur. Greșelile vin ca „problem details” (RFC 9457): le transformăm în mesaje pentru utilizator.

/** Problemele unui formular, pe câmpuri (cheile din API: „luna”, „persoana.cnp” ...). */
export type ProblemeCampuri = Record<string, string[]>

export class EroareApi extends Error {
  readonly status: number
  readonly campuri: ProblemeCampuri

  constructor(status: number, mesaj: string, campuri: ProblemeCampuri = {}) {
    super(mesaj)
    this.status = status
    this.campuri = campuri
  }
}

interface ProblemDetails {
  title?: string
  detail?: string
  errors?: ProblemeCampuri
}

function mesajImplicit(status: number): string {
  if (status === 401) return 'Sesiunea a expirat. Intrați din nou în cont.'
  if (status === 403) return 'Contul dumneavoastră nu are dreptul să facă această operație.'
  if (status === 404) return 'Informația cerută nu există (poate a fost ștearsă între timp).'
  if (status >= 500) return 'A apărut o problemă în program. Încercați din nou; dacă se repetă, anunțați echipa de suport.'
  return 'Cererea nu a putut fi îndeplinită.'
}

/** Tipul fișierelor Excel (.xlsx), cum îl cere serverul la importul angajaților. */
export const tipExcel = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'

/** Un fișier trimis ca atare, cu tipul lui (browserul nu dă mereu același tip pentru .zip sau .xlsx). */
class Fisier {
  readonly continut: Blob
  readonly tip: string

  constructor(continut: Blob, tip: string) {
    this.continut = continut
    this.tip = tip
  }
}

async function cerere<T>(metoda: string, cale: string, corp?: unknown): Promise<T> {
  let r: Response
  try {
    r = await fetch(cale, {
      method: metoda,
      credentials: 'same-origin',
      headers: corp === undefined ? undefined : { 'Content-Type': corp instanceof Fisier ? corp.tip : 'application/json' },
      body: corp === undefined ? undefined : corp instanceof Fisier ? corp.continut : JSON.stringify(corp),
    })
  } catch {
    throw new EroareApi(0, 'Serverul nu răspunde. Verificați conexiunea la internet sau încercați peste câteva minute.')
  }
  if (r.ok) {
    return (r.status === 204 ? undefined : await r.json()) as T
  }
  let p: ProblemDetails = {}
  try {
    p = (await r.json()) as ProblemDetails
  } catch {
    // Răspuns fără detalii: rămâne mesajul implicit.
  }
  // La problemele unui formular, „detail” are lista întreagă; titlul e mesajul scurt.
  const mesaj = p.errors ? (p.title ?? mesajImplicit(r.status)) : (p.detail ?? mesajImplicit(r.status))
  throw new EroareApi(r.status, mesaj, p.errors ?? {})
}

export const api = {
  get: <T>(cale: string) => cerere<T>('GET', cale),
  post: <T>(cale: string, corp?: unknown) => cerere<T>('POST', cale, corp),
  put: <T>(cale: string, corp?: unknown) => cerere<T>('PUT', cale, corp),
  delete: <T>(cale: string) => cerere<T>('DELETE', cale),
  /** Trimite o arhivă ZIP ca atare (ex. dosarul programului vechi, la import). */
  trimiteArhiva: <T>(cale: string, arhiva: Blob) => cerere<T>('POST', cale, new Fisier(arhiva, 'application/zip')),
  /** Trimite un fișier Excel (.xlsx) ca atare (ex. angajații, la import). */
  trimiteExcel: <T>(cale: string, fisier: Blob) => cerere<T>('POST', cale, new Fisier(fisier, tipExcel)),
}

/** Descarcă un fișier făcut de server (PDF, Excel ...) cu numele dat de server; greșelile vin ca EroareApi. */
export async function descarca(cale: string, mesaj403 = 'Contul dumneavoastră nu are dreptul să descarce acest fișier.'): Promise<void> {
  // Fără răspuns de la server, browserul dă doar „Failed to fetch”: mesajul spune ce s-a întâmplat (auditul, U6).
  const faraServer = new EroareApi(0, 'Serverul nu răspunde, deci fișierul nu s-a putut descărca. Verificați conexiunea și încercați din nou.')
  let r: Response
  try {
    r = await fetch(cale, { credentials: 'same-origin' })
  } catch {
    throw faraServer
  }
  if (!r.ok) {
    let mesaj = 'Fișierul nu s-a putut face. Încercați din nou.'
    let campuri: Record<string, string[]> = {}
    try {
      const p = (await r.json()) as { title?: string; detail?: string; errors?: Record<string, string[]> }
      campuri = p.errors ?? {}
      // Titlul unei greșeli neprevăzute vine de la server în engleză: atunci rămâne mesajul nostru.
      mesaj = p.errors ? Object.values(p.errors).flat().join(' ') : (p.detail ?? (r.status < 500 ? p.title : undefined) ?? mesaj)
    } catch {
      // fără detalii
    }
    if (r.status === 403) mesaj = mesaj403
    else if (r.status >= 500) mesaj = mesajImplicit(r.status)
    throw new EroareApi(r.status, mesaj, campuri)
  }
  const nume = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(r.headers.get('Content-Disposition') ?? '')?.[1] ?? 'fisier'
  let continut: Blob
  try {
    continut = await r.blob()
  } catch {
    throw faraServer
  }
  const url = URL.createObjectURL(continut)
  const a = document.createElement('a')
  a.href = url
  a.download = decodeURIComponent(nume)
  document.body.appendChild(a)
  a.click()
  a.remove()
  setTimeout(() => URL.revokeObjectURL(url), 10_000)
}
