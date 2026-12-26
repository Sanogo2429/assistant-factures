import type { Statut } from './api/types.ts'

// Adresses après « # » : le bouton Précédent du navigateur marche, sans bibliothèque de routage.

export type Route =
  | { page: 'liste'; statut: Statut | null }
  | { page: 'detail'; id: string }

export const FILTRES: { statut: Statut | null; libelle: string; lien: string }[] = [
  { statut: 'AVerifier', libelle: 'À vérifier', lien: '#/' },
  { statut: 'Validee', libelle: 'Validées', lien: '#/validees' },
  { statut: 'Rejetee', libelle: 'Rejetées', lien: '#/rejetees' },
  { statut: null, libelle: 'Toutes', lien: '#/toutes' },
]

export function lireRoute(hash: string): Route {
  const id = /^#\/factures\/([\w-]+)$/.exec(hash)?.[1]
  if (id) return { page: 'detail', id }
  const filtre = FILTRES.find(f => f.lien === hash)
  return { page: 'liste', statut: filtre ? filtre.statut : 'AVerifier' }
}

/** Vrai quand une fiche contient une saisie non enregistrée : App demande alors avant de changer de page. */
export const saisieEnCours = { active: false }

export const lienFacture = (id: string) => `#/factures/${id}`
