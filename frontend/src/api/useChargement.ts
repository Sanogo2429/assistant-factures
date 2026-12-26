import { useCallback, useEffect, useState } from 'react'

type Etat<T> =
  | { type: 'chargement' }
  | { type: 'erreur'; erreur: unknown }
  | { type: 'pret'; valeur: T }

/**
 * Charge une valeur, et la recharge quand `charger` change (à entourer de useCallback) ou à la demande.
 * `recharger` garde l'ancienne valeur affichée pendant l'attente.
 */
export function useChargement<T>(charger: (signal: AbortSignal) => Promise<T>) {
  const [etat, setEtat] = useState<Etat<T>>({ type: 'chargement' })
  const [demande, setDemande] = useState(0)

  useEffect(() => {
    setEtat({ type: 'chargement' })
  }, [charger])

  useEffect(() => {
    const annulation = new AbortController()
    charger(annulation.signal).then(
      valeur => { if (!annulation.signal.aborted) setEtat({ type: 'pret', valeur }) },
      (erreur: unknown) => { if (!annulation.signal.aborted) setEtat({ type: 'erreur', erreur }) },
    )
    return () => annulation.abort()
  }, [charger, demande])

  const recharger = useCallback(() => setDemande(n => n + 1), [])
  const remplacer = useCallback((valeur: T) => setEtat({ type: 'pret', valeur }), [])
  return { etat, recharger, remplacer }
}
