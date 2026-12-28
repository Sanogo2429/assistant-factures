import { useEffect, useRef, useState } from 'react'
import { api } from '../api/client.ts'
import type { FactureDetail } from '../api/types.ts'
import { lienFacture } from '../routes.ts'
import { resumerDepot } from '../utilitaires/affichage.ts'
import { MessageErreur } from './Messages.tsx'

const EXEMPLES = [
  { cle: 'Correcte', nom: 'Facture correcte', description: 'Tout correspond au bon de commande.' },
  { cle: 'CalculFaux', nom: 'Calcul faux', description: 'HT + TVA ne donne pas le TTC.' },
  { cle: 'Doublon', nom: 'Doublon', description: 'La même facture, envoyée deux fois.' },
  { cle: 'EcartMontant', nom: 'Écart avec le bon', description: "Le montant n'est pas celui de la commande." },
  { cle: 'BonInconnu', nom: 'Bon inconnu', description: "Le bon de commande n'existe pas." },
  { cle: 'Scan', nom: 'Scan', description: "Une image : à remplir à la main, ou simulation de l'IA." },
]

interface Props {
  /** Contenu de la liste au-dessus : quand elle grandit, elle repousse le message de dépôt. */
  liste: unknown
  onDepose: () => void
}

/** En démo, remplace le dépôt de fichiers. */
export function Exemples({ liste, onDepose }: Props) {
  const [enCours, setEnCours] = useState<string | null>(null)
  const [deposee, setDeposee] = useState<{ cle: string; nom: string; facture: FactureDetail } | null>(null)
  const [erreur, setErreur] = useState<unknown>(null)

  const resultat = useRef<HTMLDivElement>(null)
  const listeAttendue = useRef(false)

  // Le résultat s'affiche sous les exemples, parfois plus bas que l'écran.
  useEffect(() => {
    if (deposee || erreur !== null) resultat.current?.scrollIntoView({ block: 'nearest' })
  }, [deposee, erreur])

  useEffect(() => {
    if (!listeAttendue.current) return
    listeAttendue.current = false
    resultat.current?.scrollIntoView({ block: 'nearest' })
  }, [liste])

  async function deposer(cle: string, nom: string) {
    if (enCours !== null) return
    setEnCours(cle)
    setErreur(null)
    setDeposee(null)
    try {
      setDeposee({ cle, nom, facture: await api.deposerExemple(cle) })
      listeAttendue.current = true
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
      <div ref={resultat} className="resultat">
        <div role="status">
          {deposee && (
            <p className={deposee.facture.alertes.length > 0 ? 'message attention' : 'message succes'}>
              {/* « Doublon » dépose l'original et sa copie. */}
              {deposee.cle === 'Doublon'
                ? '2 factures déposées, signalées comme doublon.'
                : `${deposee.nom} : ${resumerDepot(deposee.facture.alertes.length)}.`}
              <a href={lienFacture(deposee.facture.id)}>Ouvrir la facture</a>
            </p>
          )}
        </div>
        {erreur !== null && <MessageErreur erreur={erreur} />}
      </div>
    </section>
  )
}
