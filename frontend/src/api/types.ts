// Copie des DTO de Factures.Api.

export type Statut = 'AVerifier' | 'Validee' | 'Rejetee'

export type Champ =
  | 'Fournisseur' | 'Numero' | 'Date' | 'BonCommande'
  | 'MontantHt' | 'MontantTva' | 'MontantTtc'

export interface Alerte {
  type: string
  /** Null quand l'alerte porte sur le fichier entier. */
  champ: Champ | null
  message: string
}

export interface DonneesFacture {
  fournisseur: string | null
  numero: string | null
  date: string | null
  numeroBonCommande: string | null
  montantHt: number | null
  montantTva: number | null
  montantTtc: number | null
}

export interface FactureResume {
  id: string
  fournisseur: string | null
  numero: string | null
  date: string | null
  montantTtc: number | null
  statut: Statut
  deposeeLe: string
  alertes: Alerte[]
}

export interface FactureDetail {
  id: string
  version: number
  donnees: DonneesFacture
  statut: Statut
  motif: string | null
  deposeeLe: string
  decideeLe: string | null
  nomFichier: string
  typeContenu: string
  alertes: Alerte[]
}

export interface ResultatImport {
  ajoutes: number
  misAJour: number
}
