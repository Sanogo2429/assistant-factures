import { useCallback, useEffect } from 'react'
import { api, ErreurApi } from '../api/client.ts'
import { useChargement } from '../api/useChargement.ts'
import { Document } from '../composants/Document.tsx'
import { Fiche } from '../composants/Fiche.tsx'
import { Chargement, MessageErreur } from '../composants/Messages.tsx'

export function Detail({ id }: { id: string }) {
  const charger = useCallback((signal: AbortSignal) => api.obtenir(id, signal), [id])
  const { etat, recharger, remplacer } = useChargement(charger)

  useEffect(() => { document.title = 'Facture - Assistant factures' }, [])

  if (etat.type === 'chargement') return <Chargement>Chargement de la facture…</Chargement>
  if (etat.type === 'erreur') {
    const introuvable = etat.erreur instanceof ErreurApi && etat.erreur.statut === 404
    return (
      <MessageErreur erreur={etat.erreur}>
        {!introuvable && <button type="button" onClick={recharger}>Réessayer</button>}
        <a href="#/">Retour à la liste</a>
      </MessageErreur>
    )
  }

  const facture = etat.valeur
  return (
    <div className="detail">
      <Document id={facture.id} nom={facture.nomFichier} type={facture.typeContenu} />
      <Fiche facture={facture} onChange={remplacer} onRecharger={recharger} />
    </div>
  )
}
