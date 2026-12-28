import type { DonneesFacture, FactureDetail, FactureResume, ResultatImport, Statut } from './types.ts'

/** Version publique du site, construite avec VITE_DEMO=true. */
export const DEMO = import.meta.env.VITE_DEMO === 'true'

const SANS_REPONSE = DEMO
  ? 'La démo ne répond pas. Réessayez dans une minute.'
  : 'Le serveur ne répond pas. Vérifiez que Factures.Api est démarrée, puis réessayez.'

// Vide dans Docker et sur Vercel : le site et l'API y ont la même adresse.
const adresse = (import.meta.env.VITE_API_URL ?? '').replace(/\/+$/, '')

/** Erreur dont le message peut être montré tel quel. `statut` vaut 0 si l'API n'a pas répondu. */
export class ErreurApi extends Error {
  readonly statut: number
  readonly details: string[]

  constructor(message: string, statut: number, details: string[] = []) {
    super(message)
    this.statut = statut
    this.details = details
  }
}

async function appeler(chemin: string, options?: RequestInit): Promise<Response> {
  let reponse: Response
  try {
    reponse = await fetch(adresse + chemin, options)
  } catch (erreur) {
    if (options?.signal?.aborted) throw erreur
    throw new ErreurApi(SANS_REPONSE, 0)
  }
  if (reponse.ok) return reponse

  // Dans Docker et sur Vercel, un intermédiaire répond à la place de l'API arrêtée ou endormie.
  if (reponse.status === 502 || reponse.status === 504) throw new ErreurApi(SANS_REPONSE, 0)

  // Les erreurs de l'API sont des ProblemDetails, avec un message en français.
  const probleme = await reponse.json().catch(() => null) as { detail?: string; erreurs?: string[] } | null
  throw new ErreurApi(
    probleme?.detail ?? "Une erreur s'est produite. Réessayez plus tard.",
    reponse.status,
    probleme?.erreurs,
  )
}

async function json<T>(chemin: string, options?: RequestInit): Promise<T> {
  return await (await appeler(chemin, options)).json() as T
}

function corpsJson(methode: string, corps: unknown): RequestInit {
  return { method: methode, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corps) }
}

function envoiFichier(fichier: File): RequestInit {
  const formulaire = new FormData()
  formulaire.append('fichier', fichier)
  return { method: 'POST', body: formulaire }
}

export const api = {
  lister: (statut: Statut | null, signal: AbortSignal) =>
    json<FactureResume[]>(`/api/factures${statut ? `?statut=${statut}` : ''}`, { signal }),

  obtenir: (id: string, signal: AbortSignal) =>
    json<FactureDetail>(`/api/factures/${encodeURIComponent(id)}`, { signal }),

  adresseDocument: (id: string) => `${adresse}/api/factures/${encodeURIComponent(id)}/document`,

  deposer: (fichier: File) => json<FactureDetail>('/api/factures', envoiFichier(fichier)),

  corriger: (id: string, version: number, donnees: DonneesFacture) =>
    json<FactureDetail>(`/api/factures/${id}`, corpsJson('PUT', { version, donnees })),

  valider: (id: string, version: number, motif: string | null) =>
    json<FactureDetail>(`/api/factures/${id}/validation`, corpsJson('POST', { version, motif })),

  rejeter: (id: string, version: number, motif: string) =>
    json<FactureDetail>(`/api/factures/${id}/rejet`, corpsJson('POST', { version, motif })),

  /** En démo : ouvre l'espace du visiteur, ou retrouve le sien. Le serveur pose un cookie. */
  ouvrirDemo: (signal: AbortSignal) => json<unknown>('/api/demo/espace', { method: 'POST', signal }),

  recommencerDemo: () => json<unknown>('/api/demo/recommencer', { method: 'POST' }),

  deposerExemple: (exemple: string) => json<FactureDetail>('/api/demo/factures', corpsJson('POST', { exemple })),

  importerBons: (fichier: File) => json<ResultatImport>('/api/bons-commande/import', envoiFichier(fichier)),

  async exporter() {
    const reponse = await appeler('/api/factures/export')
    const nom = /filename="?([^";]+)"?/.exec(reponse.headers.get('Content-Disposition') ?? '')?.[1]
    return { nom: nom ?? 'factures-validees.csv', contenu: await reponse.blob() }
  },
}

export function messageErreur(erreur: unknown): string {
  return erreur instanceof ErreurApi ? erreur.message : "Une erreur s'est produite. Rechargez la page."
}
