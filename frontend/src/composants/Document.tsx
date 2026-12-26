import { memo } from 'react'
import { api } from '../api/client.ts'

/** Mémorisé : enregistrer la fiche ne doit pas recharger le PDF ni perdre la page affichée. */
export const Document = memo(function Document({ id, nom, type }: { id: string; nom: string; type: string }) {
  const adresse = api.adresseDocument(id)
  return (
    <section className="document" aria-label="Document d'origine">
      <p>
        <span className="nom-fichier">{nom}</span>{' '}
        <a href={adresse} target="_blank" rel="noreferrer">Ouvrir dans un nouvel onglet</a>
      </p>
      {type.startsWith('image/')
        ? <img src={adresse} alt={`Facture ${nom}`} />
        : <iframe src={adresse} title={`Facture ${nom}`} />}
    </section>
  )
})
