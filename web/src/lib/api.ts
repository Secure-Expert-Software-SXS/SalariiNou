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

async function cerere<T>(metoda: string, cale: string, corp?: unknown): Promise<T> {
  let r: Response
  try {
    r = await fetch(cale, {
      method: metoda,
      credentials: 'same-origin',
      headers: corp === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: corp === undefined ? undefined : JSON.stringify(corp),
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
}
