import type { Alerte, Champ, FactureResume, Statut } from '../api/types.ts'

/**
 * Alertes à montrer sous un champ pendant la saisie. Dès qu'il est rempli, « … est manquant » n'est plus vrai.
 * Les autres alertes restent : seul le serveur peut dire si la nouvelle valeur les corrige.
 */
export function alertesDuChamp(alertes: Alerte[], champ: Champ, saisie: string): Alerte[] {
  const rempli = saisie.trim() !== ''
  return alertes.filter(a =>
    a.champ === champ && !(rempli && (a.type === 'ChampManquant' || a.type === 'BonAbsent')))
}

/** Une fois la facture validée ou rejetée, il n'y a plus rien à vérifier : le titre rappelle seulement les alertes. */
export function titreSignales(statut: Statut, nombre: number): string {
  if (statut === 'AVerifier') return 'À vérifier en premier'
  return nombre > 1 ? 'Alertes signalées' : 'Alerte signalée'
}

/** Un dépôt peut ajouter une alerte à une facture déposée juste avant : on reprend les nombres du serveur. */
export function actualiserAlertes<T extends { id?: string; alertes?: number }>(
  envois: T[], factures: Pick<FactureResume, 'id' | 'alertes'>[],
): T[] {
  const nombres = new Map(factures.map(f => [f.id, f.alertes.length]))
  return envois.map(e => {
    const alertes = e.id === undefined ? undefined : nombres.get(e.id)
    return alertes === undefined ? e : { ...e, alertes }
  })
}
