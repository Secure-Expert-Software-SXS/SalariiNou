import { useEffect } from 'react'

// Lucrul de la tastatură, pentru toate ecranele (oamenii vin din programul FoxPro și lucrează aproape doar cu tastatura):
// - Enter într-un câmp de formular trece la câmpul următor; pe ultimul câmp salvează formularul.
// - Ctrl+S salvează formularul în care e cursorul (sau singurul formular de pe ecran).
// - Esc într-un formular apasă „Renunță”.
// - F1 arată scurtăturile; F3 sau Ctrl+K duce la căutarea angajatului; Alt+literă deschide ecranele dese.
// Un ecran care tratează singur o tastă (de exemplu Enter în căutare) oprește regula comună cu preventDefault().

/** Scurtăturile, așa cum apar în fereastra de ajutor (F1) și în explicațiile butoanelor. */
export const scurtaturi: { taste: string; ce: string }[] = [
  { taste: 'Enter', ce: 'Trece la câmpul următor; pe ultimul câmp salvează' },
  { taste: 'Shift+Enter', ce: 'Înapoi la câmpul de dinainte' },
  { taste: 'Ctrl+S', ce: 'Salvează formularul' },
  { taste: 'Esc', ce: 'Renunță la modificările din formular' },
  { taste: 'F3 sau Ctrl+K', ce: 'Caută un angajat' },
  { taste: 'Alt+↓ / Alt+↑', ce: 'În luna de lucru: angajatul următor / de dinainte' },
  { taste: '↓ ↑, Enter', ce: 'În liste: rândul următor / de dinainte, Enter îl deschide' },
  { taste: 'Alt+A', ce: 'Angajați' },
  { taste: 'Alt+L', ce: 'Luna de lucru' },
  { taste: 'Alt+C', ce: 'Calculul lunii' },
  { taste: 'Alt+S', ce: 'Statul de plată' },
  { taste: 'F1', ce: 'Această listă' },
]

/** Ecranele cu scurtătură Alt+literă. */
const ecrane: Record<string, string> = { a: '/angajati', l: '/luna', c: '/calcul', s: '/stat-de-plata' }

const selectorCampuri = [
  'input:not([type=hidden]):not([type=button]):not([type=submit]):not([type=reset]):not([type=file]):not([type=search])',
  'select',
  'textarea',
].join(',')

/** Câmpurile în care se poate scrie, în ordinea de pe ecran. */
function campuri(form: HTMLFormElement): HTMLElement[] {
  return Array.from(form.querySelectorAll<HTMLElement>(selectorCampuri)).filter((c) => {
    const el = c as HTMLInputElement
    return !el.disabled && !el.readOnly && c.tabIndex >= 0 && c.getClientRects().length > 0
  })
}

function treciLa(c: HTMLElement) {
  c.focus()
  // Ca în programul vechi: textul câmpului e selectat, deci ce se tastează îl înlocuiește.
  if (c instanceof HTMLInputElement && ['text', 'search', 'tel', 'email', 'number', 'password', ''].includes(c.type)) c.select()
}

/** Formularul în care e cursorul; altfel singurul formular de pe ecran (în afara ferestrelor de dialog). */
function formularActiv(): HTMLFormElement | null {
  const din = (document.activeElement as HTMLElement | null)?.closest('form')
  if (din) return din
  const toate = Array.from(document.querySelectorAll('main form')).filter((f) => f.getClientRects().length > 0)
  return toate.length === 1 ? (toate[0] as HTMLFormElement) : null
}

function laTasta(e: KeyboardEvent, navigheaza: (la: string) => void, ajutor: () => void) {
  if (e.defaultPrevented || e.isComposing) return
  const tinta = e.target as HTMLElement

  if (e.key === 'F1') {
    e.preventDefault()
    ajutor()
    return
  }
  if (e.key === 'F3' || (e.ctrlKey && !e.altKey && e.key.toLowerCase() === 'k')) {
    e.preventDefault()
    const cautare = document.querySelector<HTMLInputElement>('main input[type=search]')
    if (cautare) treciLa(cautare)
    else navigheaza('/angajati')
    return
  }
  if (e.ctrlKey && !e.altKey && e.key.toLowerCase() === 's') {
    // Fără formular, Ctrl+S tot nu deschide salvarea paginii din browser.
    e.preventDefault()
    formularActiv()?.requestSubmit()
    return
  }
  if (e.altKey && !e.ctrlKey && !e.shiftKey && ecrane[e.key.toLowerCase()]) {
    e.preventDefault()
    navigheaza(ecrane[e.key.toLowerCase()])
    return
  }

  const form = tinta.closest('form')
  if (!form || tinta.closest('[role=dialog],[role=alertdialog]')) return
  if (e.key === 'Escape') {
    const renunta = form.querySelector<HTMLButtonElement>('[data-renunta]:not(:disabled)')
    if (renunta) {
      e.preventDefault()
      renunta.click()
    }
    return
  }
  if (e.key !== 'Enter' || e.ctrlKey || e.altKey || !tinta.matches(selectorCampuri) || tinta instanceof HTMLTextAreaElement) return
  const lista = campuri(form)
  const pozitie = lista.indexOf(tinta)
  if (pozitie < 0) return
  e.preventDefault()
  const urmator = lista[pozitie + (e.shiftKey ? -1 : 1)]
  if (urmator) treciLa(urmator)
  else if (!e.shiftKey) form.requestSubmit()
}

/** Pune regulile comune de tastatură pe tot ecranul (o dată, în cadrul aplicației). */
export function useTastaturaGlobala(navigheaza: (la: string) => void, ajutor: () => void) {
  useEffect(() => {
    const asculta = (e: KeyboardEvent) => laTasta(e, navigheaza, ajutor)
    document.addEventListener('keydown', asculta)
    return () => document.removeEventListener('keydown', asculta)
  }, [navigheaza, ajutor])
}

/**
 * Săgețile într-o listă de rânduri: ↓ și ↑ mută la rândul următor / de dinainte, Home și End la capete, Enter îl
 * deschide (apasă pe el). Rândurile au `data-rand` și `tabIndex`; se pune pe elementul care le cuprinde.
 */
export function laSageti(e: React.KeyboardEvent<HTMLElement>) {
  const rand = (e.target as HTMLElement).closest<HTMLElement>('[data-rand]')
  if (!rand) return
  const randuri = Array.from(e.currentTarget.querySelectorAll<HTMLElement>('[data-rand]'))
  const i = randuri.indexOf(rand)
  const muta = (j: number) => {
    e.preventDefault()
    randuri[Math.max(0, Math.min(randuri.length - 1, j))]?.focus()
  }
  if (e.key === 'ArrowDown') muta(i + 1)
  else if (e.key === 'ArrowUp') muta(i - 1)
  else if (e.key === 'Home') muta(0)
  else if (e.key === 'End') muta(randuri.length - 1)
  else if (e.key === 'Enter' && e.target === rand) {
    e.preventDefault()
    rand.click()
  }
}

const CAMPURI =
  'input:not([type=hidden]):not([disabled]):not([readonly]), select:not([disabled]), textarea:not([disabled]):not([readonly]), [role=combobox]:not([disabled]):not([aria-disabled=true])'

/** Pune cursorul în primul câmp al unei părți din ecran; spune dacă a găsit unul. */
export function focalizeazaPrimul(el: Element | null | undefined): boolean {
  const camp = el?.querySelector<HTMLElement>(CAMPURI)
  camp?.focus()
  return !!camp
}

/**
 * Se pune ca `ref` pe locul unde apare un formular (după „Modifică”, „Adaugă”, „Continuă”): cursorul trece în primul
 * lui câmp, ca lucrul să continue de la tastatură (auditul, U5). Funcția e mereu aceeași, deci se cheamă o singură dată,
 * când formularul apare.
 */
export function primulCamp(el: HTMLElement | null) {
  if (el) requestAnimationFrame(() => focalizeazaPrimul(el))
}

/**
 * După ce un formular s-a închis (salvat, renunțat, șters), cursorul se întoarce pe butonul care îl deschisese, găsit după
 * `data-revenire`; dacă nu mai e, pe butonul de rezervă.
 */
export function revino(cheie: string, rezerva?: HTMLElement | null) {
  requestAnimationFrame(() => {
    const buton = document.querySelector<HTMLElement>(`[data-revenire="${CSS.escape(cheie)}"]:not([disabled])`) ?? rezerva
    buton?.focus()
  })
}
