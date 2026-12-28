import { useEffect, useRef, useState, type ReactNode } from 'react'
import { api, ErreurApi } from '../api/client.ts'
import { attendreReveil } from '../utilitaires/reveil.ts'
import { Chargement, MessageErreur } from './Messages.tsx'
import { Recommencer } from './recommencer.ts'

const LIENS = [
  { nom: 'Portfolio', adresse: 'https://mohamed-sanogo.vercel.app' },
  { nom: 'GitHub', adresse: 'https://github.com/Sanogo2429' },
  { nom: 'LinkedIn', adresse: 'https://linkedin.com/in/mohamed-ismael-sanogo' },
]

type Etat = { type: 'attente' } | { type: 'pret' } | { type: 'erreur'; erreur: unknown }

/**
 * Entoure le site en démo : bandeau, guide, et ouverture de l'espace du visiteur.
 * Tout s'affiche sans attendre l'API, que l'hébergeur gratuit endort après 15 minutes sans visite.
 */
export function Demo({ guide, children }: { guide: boolean; children: ReactNode }) {
  const [etat, setEtat] = useState<Etat>({ type: 'attente' })
  const [lent, setLent] = useState(false)
  // Change à chaque nouvel espace, pour ne rien garder de l'ancien à l'écran.
  const [numero, setNumero] = useState(0)
  const [essai, setEssai] = useState(0)
  const occupe = useRef(false)

  useEffect(() => {
    const annulation = new AbortController()
    const { signal } = annulation
    ouvrir(() => api.ouvrirDemo(signal), signal).then(
      () => { if (!signal.aborted) setEtat({ type: 'pret' }) },
      (erreur: unknown) => { if (!signal.aborted) setEtat({ type: 'erreur', erreur }) },
    )
    return () => annulation.abort()
  }, [essai])

  useEffect(() => {
    if (etat.type !== 'attente') return
    const minuterie = setTimeout(() => setLent(true), 1500)
    return () => {
      clearTimeout(minuterie)
      setLent(false)
    }
  }, [etat])

  async function recommencer() {
    if (occupe.current || !confirm('Effacer vos essais et recommencer la démo ?')) return
    occupe.current = true
    setEtat({ type: 'attente' })
    try {
      await ouvrir(api.recommencerDemo)
      location.hash = '#/'
      setNumero(n => n + 1)
      setEtat({ type: 'pret' })
    } catch (erreur) {
      setEtat({ type: 'erreur', erreur })
    } finally {
      occupe.current = false
    }
  }

  return (
    <>
      <div className="bandeau-demo">
        <p>
          <span className="long">Démo avec des factures fictives. Vos essais sont effacés après 24 h.</span>
          <span className="court" aria-hidden="true">Démo fictive, effacée après 24 h.</span>
        </p>
        <button type="button" aria-disabled={etat.type === 'attente'} onClick={() => void recommencer()}>
          Recommencer<span className="long"> la démo</span>
        </button>
      </div>
      <main>
        {guide && (
          <section className="guide" aria-labelledby="titre-guide">
            <h2 id="titre-guide">Que faire ici ?</h2>
            <ol>
              <li><strong>Ouvrez</strong> une facture en alerte<span className="long"> : l'erreur est expliquée sous le champ concerné.</span></li>
              <li><strong>Décidez</strong><span className="long"> : corrigez, validez avec un motif, ou rejetez.</span></li>
              <li><strong>Exportez</strong><span className="long"> les factures validées, puis ouvrez le fichier dans Excel.</span></li>
            </ol>
          </section>
        )}
        {etat.type === 'attente' && (
          <Chargement>{lent ? 'La démo se réveille, environ une minute.' : 'Ouverture de la démo…'}</Chargement>
        )}
        {etat.type === 'erreur' && (
          <MessageErreur erreur={etat.erreur}>
            <button type="button" onClick={() => { setEtat({ type: 'attente' }); setEssai(n => n + 1) }}>Réessayer</button>
          </MessageErreur>
        )}
        {etat.type === 'pret' && (
          <Recommencer key={numero} value={() => void recommencer()}>{children}</Recommencer>
        )}
      </main>
      <footer className="pied">
        <p>
          Conçu et piloté par Mohamed Ismael Sanogo, développé avec Claude Code. Je cherche une alternance ou un
          stage en développement full stack et en intelligence artificielle.
        </p>
        <ul>
          {LIENS.map(l => (
            <li key={l.adresse}><a href={l.adresse} target="_blank" rel="noopener">{l.nom}</a></li>
          ))}
        </ul>
      </footer>
    </>
  )
}

function ouvrir(action: () => Promise<unknown>, signal?: AbortSignal) {
  // Statut 0 : aucune réponse de l'API, ou réponse d'un intermédiaire à sa place.
  const endormie = (e: unknown) => e instanceof ErreurApi && e.statut === 0
  return attendreReveil(action, endormie, { limite: 180_000, pause: 3000, signal })
}
