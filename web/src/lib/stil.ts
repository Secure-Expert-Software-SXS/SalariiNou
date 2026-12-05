// Varianta de stil a aplicației (cât timp se alege între variante): ?stil=farmacie|plansa|amurg, ținută în browser.
export const stiluri = ['farmacie', 'plansa', 'amurg'] as const

export function aplicaStilul() {
  const dinAdresa = new URLSearchParams(window.location.search).get('stil')
  if (dinAdresa && (stiluri as readonly string[]).includes(dinAdresa)) {
    localStorage.setItem('stil', dinAdresa)
  }
  document.documentElement.dataset.theme = localStorage.getItem('stil') ?? 'farmacie'
}
