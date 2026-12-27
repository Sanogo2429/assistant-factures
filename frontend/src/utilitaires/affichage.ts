import type { Statut } from '../api/types.ts'

export const LIBELLES_STATUT: Record<Statut, string> = {
  AVerifier: 'À vérifier',
  Validee: 'Validée',
  Rejetee: 'Rejetée',
}

/** « 2026-03-01 » devient « 01/03/2026 ». Sans passer par Date, qui peut décaler d'un jour. */
export function afficherDate(date: string | null): string {
  return date === null ? '—' : date.split('-').reverse().join('/')
}

// Toujours l'heure de Paris, comme dans l'export et les messages du serveur.
const formatInstant = new Intl.DateTimeFormat(
  'fr-FR', { dateStyle: 'short', timeStyle: 'short', timeZone: 'Europe/Paris' })

export function afficherInstant(instant: string): string {
  return formatInstant.format(new Date(instant))
}

export function pluriel(nombre: number, singulier: string, auPluriel = `${singulier}s`): string {
  return `${nombre} ${Math.abs(nombre) < 2 ? singulier : auPluriel}`
}
