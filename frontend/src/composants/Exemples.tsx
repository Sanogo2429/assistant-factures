import { useState } from 'react'
import { api } from '../api/client.ts'
import type { FactureDetail } from '../api/types.ts'
import { lienFacture } from '../routes.ts'
import { pluriel } from '../utilitaires/affichage.ts'
import { MessageErreur } from './Messages.tsx'

const EXEMPLES = [
  { cle: 'Correcte', nom: 'Facture correcte', description: 'Tout correspond au bon de commande.' },
  { cle: 'CalculFaux', nom: 'Calcul faux', description: 'HT + TVA ne donne pas le TTC.' },
  { cle: 'Doublon', nom: 'Doublon', description: 'La même facture, envoyée deux fois.' },
  { cle: 'EcartMontant', nom: 'Écart avec le bon', description: "Le montant n'est pas celui de la commande." },
  { cle: 'BonInconnu', nom: 'Bon inconnu', description: "Le bon de commande n'existe pas." },
  { cle: 'Scan', nom: 'Scan', description: 'Une image : les champs sont à remplir à la main.' },
]

/** En démo, remplace le dépôt de fichiers. */
export function Exemples({ onDepose }: { onDepose: () => void }) {
  const [enCours, setEnCours] = useState<string | null>(null)
  const [deposee, setDeposee] = useState<{ nom: string; facture: FactureDetail } | null>(null)
  const [erreur, setErreur] = useState<unknown>(null)

  async function deposer(cle: string, nom: string) {
    if (enCours !== null) return
    setEnCours(cle)
    setErreur(null)
    setDeposee(null)
    try {
      setDeposee({ nom, facture: await api.deposerExemple(cle) })
      onDepose()
    } catch (e) {
      setErreur(e)
    } finally {
      setEnCours(null)
    }
  }

  return (
    <section className="depot" aria-labelledby="titre-exemples">
      <h2 id="titre-exemples">Déposer une facture d'exemple</h2>
      <ul className="exemples">
        {EXEMPLES.map(e => (
          <li key={e.cle}>
            <button type="button" aria-disabled={enCours !== null} onClick={() => void deposer(e.cle, e.nom)}>
              <strong>{e.nom}</strong>
              <span>{enCours === e.cle ? 'Lecture en cours…' : e.description}</span>
            </button>
          </li>
        ))}
      </ul>
      <div role="status">
        {deposee && (
          <p className="message succes">
            {deposee.nom} : déposée, {deposee.facture.alertes.length === 0
              ? 'aucune alerte'
              : pluriel(deposee.facture.alertes.length, 'alerte')}.
            <a href={lienFacture(deposee.facture.id)}>Ouvrir la facture</a>
          </p>
        )}
      </div>
      {erreur !== null && <MessageErreur erreur={erreur} />}
    </section>
  )
}
