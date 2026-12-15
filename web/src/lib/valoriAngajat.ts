import type { CategorieOug63, Contract, FelContract, Incadrare, Persoana, RudaIntretinere, Salariu, Vechime } from './angajati'
import { numar, sauNull } from './formular'
import { formatNumar } from './format'

// Valorile din formularele unui angajat (date personale, contract, încadrare, vechime), cum le țin câmpurile (text),
// și conversia lor în ce așteaptă serverul. Aceleași la angajare și la modificările din fișă.

export interface ValoriIntretinut {
  nume: string
  prenume: string
  cnp: string
  ruda: RudaIntretinere
  inIntretinere: boolean
  laScoala: boolean
}

export interface ValoriPersonale {
  cnp: string
  nume: string
  prenume: string
  numeAnterior: string
  initiala: string
  serieActIdentitate: string
  actEliberatDe: string
  dataActIdentitate: string
  strada: string
  numar: string
  bloc: string
  scara: string
  etaj: string
  apartament: string
  localitate: string
  judet: string
  telefon: string
  /** „nu”, „limita” (pentru limită de vârstă) sau „alta” (alt fel de pensie). */
  pensie: 'nu' | 'limita' | 'alta'
  elevStudent: boolean
  gradHandicapId: string
  persoaneIntretinere: ValoriIntretinut[]
  /** Versiunea datelor din care pornește formularul (lipsește la angajare). */
  versiune?: number
}

export function valoriPersonale(p?: Persoana, cnp = ''): ValoriPersonale {
  return {
    cnp: p?.cnp ?? cnp,
    nume: p?.nume ?? '',
    prenume: p?.prenume ?? '',
    numeAnterior: p?.numeAnterior ?? '',
    initiala: p?.initiala ?? '',
    serieActIdentitate: p?.serieActIdentitate ?? '',
    actEliberatDe: p?.actEliberatDe ?? '',
    dataActIdentitate: p?.dataActIdentitate ?? '',
    strada: p?.strada ?? '',
    numar: p?.numar ?? '',
    bloc: p?.bloc ?? '',
    scara: p?.scara ?? '',
    etaj: p?.etaj ?? '',
    apartament: p?.apartament ?? '',
    localitate: p?.localitate ?? '',
    judet: p?.judet ?? '',
    telefon: p?.telefon ?? '',
    pensie: !p?.pensionar ? 'nu' : p.pensieLimitaVarsta ? 'limita' : 'alta',
    elevStudent: p?.elevStudent ?? false,
    gradHandicapId: p?.gradHandicapId ? String(p.gradHandicapId) : '',
    persoaneIntretinere: (p?.persoaneIntretinere ?? []).map(({ nume, prenume, cnp: c, ruda, inIntretinere, laScoala }) => ({
      nume,
      prenume,
      cnp: c,
      ruda,
      inIntretinere,
      laScoala,
    })),
    versiune: p?.versiune,
  }
}

export function datePersonale({ pensie, ...v }: ValoriPersonale) {
  return {
    ...v,
    pensionar: pensie !== 'nu',
    pensieLimitaVarsta: pensie === 'limita',
    dataActIdentitate: sauNull(v.dataActIdentitate),
    gradHandicapId: v.gradHandicapId ? Number(v.gradHandicapId) : null,
  }
}

export interface ValoriContract {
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
  /** Versiunea datelor din care pornește formularul (lipsește la angajare). */
  versiune?: number
}

export function valoriContract(c?: Contract, principal = true): ValoriContract {
  return {
    nrContract: c?.nrContract ? String(c.nrContract) : '',
    fel: c?.fel ?? 'ContractDeMunca',
    locDeMuncaPrincipal: (c?.locDeMuncaPrincipal ?? principal) ? 'da' : 'nu',
    temporar: c?.temporar ? 'da' : 'nu',
    sursaFinantare: c?.sursaFinantare ?? '',
    casaAsigurari: c?.casaAsigurari ?? '',
    bancaId: c?.bancaId ? String(c.bancaId) : '',
    contBancar: c?.contBancar ?? '',
    sindicatId: c?.sindicatId ? String(c.sindicatId) : '',
    faraImpozit: c?.faraImpozit ?? false,
    faraBonuri: c?.faraBonuri ?? false,
    versiune: c?.versiune,
  }
}

export function dateContract(v: ValoriContract) {
  return {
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
    versiune: v.versiune ?? null,
  }
}

export interface ValoriIncadrare {
  functieId: string
  locMuncaId: string
  regimLucruId: string
  salariuTarifar: string
  /** Salariul din martie 2018; gol = necompletat. */
  salariuMartie2018: string
  categorieOug63: CategorieOug63 | ''
  specialitate: string
  grad: string
  /** Indicativul condițiilor de muncă din D112, ca text („0” = normale). */
  conditiiMunca: string
}

export function valoriIncadrare(inc?: Incadrare, salariu?: Salariu): ValoriIncadrare {
  return {
    functieId: inc?.functieId ? String(inc.functieId) : '',
    locMuncaId: inc?.locMuncaId ? String(inc.locMuncaId) : '',
    regimLucruId: inc?.regimLucruId ? String(inc.regimLucruId) : '',
    salariuTarifar: salariu ? formatNumar(salariu.valoare) : '',
    salariuMartie2018: inc?.salariuMartie2018 ? formatNumar(inc.salariuMartie2018) : '',
    categorieOug63: inc?.categorieOug63 ?? '',
    specialitate: inc?.specialitate ?? '',
    grad: inc?.grad ?? '',
    conditiiMunca: String(inc?.conditiiMunca ?? 0),
  }
}

export function dateIncadrare(v: ValoriIncadrare) {
  return {
    functieId: Number(v.functieId) || 0,
    locMuncaId: Number(v.locMuncaId) || 0,
    regimLucruId: Number(v.regimLucruId) || 0,
    salariuTarifar: numar(v.salariuTarifar) ?? 0,
    salariuMartie2018: numar(v.salariuMartie2018) ?? 0,
    categorieOug63: v.categorieOug63 || null,
    specialitate: v.specialitate,
    grad: v.grad,
    conditiiMunca: Number(v.conditiiMunca) || 0,
  }
}

export interface ValoriVechime {
  ani: string
  luni: string
  zile: string
  laData: string
}

export function valoriVechime(v?: Vechime): ValoriVechime {
  return { ani: String(v?.ani ?? 0), luni: String(v?.luni ?? 0), zile: String(v?.zile ?? 0), laData: v?.laData ?? '' }
}

/** Câmpurile goale sau greșite ajung la server ca -1, ca să primească mesajul lui („între 0 și 11”). */
export function dateVechime(v: ValoriVechime) {
  return { ani: numar(v.ani) ?? -1, luni: numar(v.luni) ?? -1, zile: numar(v.zile) ?? -1, laData: v.laData || null }
}
