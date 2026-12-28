import { useCallback, useEffect } from 'react'
import { api, ErreurApi } from '../api/client.ts'
import { useChargement } from '../api/useChargement.ts'
import { Document } from '../composants/Document.tsx'
import { Fiche } from '../composants/Fiche.tsx'
import { Chargement, MessageErreur } from '../composants/Messages.tsx'
import { usePetitEcran } from '../utilitaires/usePetitEcran.ts'

export function Detail({ id }: { id: string }) {
  const charger = useCallback((signal: AbortSignal) => api.obtenir(id, signal), [id])
  const petitEcran = usePetitEcran()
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
  const documentOrigine = <Document id={facture.id} nom={facture.nomFichier} type={facture.typeContenu} />
  return (
    <div className="detail">
      {!petitEcran && documentOrigine}
      <Fiche
        facture={facture}
        documentIntegre={petitEcran ? documentOrigine : null}
        onChange={remplacer}
        onRecharger={recharger}
      />
    </div>
  )
}
