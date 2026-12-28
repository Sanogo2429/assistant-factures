import type { DonneesFacture } from '../api/types.ts'

/** Seul exemple de la démo dont la lecture par IA est simulée : un scan, que la lecture locale laisse vide. */
const FICHIER_SIMULE = 'facture-04.pdf'

/** Valeurs écrites à l'avance : aucune IA n'est appelée. Un test les compare à donnees-test/bonnes-reponses.json. */
export const LECTURE_SIMULEE: DonneesFacture = {
  fournisseur: 'Électricité Morel SARL',
  numero: 'FA26-0093',
  date: '2026-03-03',
  numeroBonCommande: 'BC-2026-004',
  montantHt: 890.75,
  montantTva: 178.15,
  montantTtc: 1068.9,
}

export function estSimulable(demo: boolean, nomFichier: string): boolean {
  return demo && nomFichier === FICHIER_SIMULE
}
