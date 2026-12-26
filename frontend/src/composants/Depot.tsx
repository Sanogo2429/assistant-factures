import { useEffect, useState, type DragEvent } from 'react'
import { api, messageErreur } from '../api/client.ts'
import { lienFacture } from '../routes.ts'
import { pluriel } from '../utilitaires/affichage.ts'
import { BoutonFichier } from './BoutonFichier.tsx'

const TAILLE_MAX = 10 * 1024 * 1024

interface Envoi {
  cle: number
  nom: string
  etat: 'attente' | 'envoi' | 'depose' | 'refuse'
  message?: string
  id?: string
}

let prochaineCle = 0

/** Dépose les fichiers un par un : l'échec d'un fichier n'empêche pas les suivants. */
export function Depot({ onDepose }: { onDepose: () => void }) {
  const [envois, setEnvois] = useState<Envoi[]>([])
  const [survol, setSurvol] = useState(false)
  const occupe = envois.some(e => e.etat === 'attente' || e.etat === 'envoi')

  useEffect(() => {
    if (!occupe) return
    const retenir = (e: BeforeUnloadEvent) => e.preventDefault()
    window.addEventListener('beforeunload', retenir)
    return () => window.removeEventListener('beforeunload', retenir)
  }, [occupe])

  async function deposer(fichiers: File[]) {
    const lot = fichiers.map(fichier => ({ fichier, cle: prochaineCle++ }))
    setEnvois(lot.map(({ fichier, cle }) => ({ cle, nom: fichier.name, etat: 'attente' })))
    const noter = (cle: number, changement: Partial<Envoi>) =>
      setEnvois(actuels => actuels.map(e => e.cle === cle ? { ...e, ...changement } : e))

    for (const { fichier, cle } of lot) {
      if (fichier.size > TAILLE_MAX) {
        noter(cle, { etat: 'refuse', message: 'Le fichier dépasse 10 Mo.' })
        continue
      }
      noter(cle, { etat: 'envoi' })
      try {
        const facture = await api.deposer(fichier)
        const alertes = facture.alertes.length
        noter(cle, {
          etat: 'depose',
          id: facture.id,
          message: alertes === 0 ? 'Déposée, aucune alerte' : `Déposée, ${pluriel(alertes, 'alerte')}`,
        })
        onDepose()
      } catch (erreur) {
        noter(cle, { etat: 'refuse', message: messageErreur(erreur) })
      }
    }
  }

  function lacher(e: DragEvent) {
    e.preventDefault()
    setSurvol(false)
    const fichiers = [...e.dataTransfer.files]
    if (!occupe && fichiers.length > 0) void deposer(fichiers)
  }

  return (
    <section
      className={survol ? 'depot survol' : 'depot'}
      aria-label="Dépôt de factures"
      onDragOver={e => { e.preventDefault(); setSurvol(true) }}
      onDragLeave={() => setSurvol(false)}
      onDrop={lacher}
    >
      <div className="depot-choix">
        <BoutonFichier
          libelle="Déposer des factures"
          accepte=".pdf,.png,.jpg,.jpeg"
          plusieurs
          principal
          occupe={occupe}
          onChoisir={f => void deposer(f)}
        />
        <p className="aide">PDF, PNG ou JPG, 10 Mo au plus. Vous pouvez aussi glisser les fichiers ici.</p>
      </div>

      {envois.length > 0 && (
        <div role="status">
          <ul className="envois">
            {envois.map(e => (
              <li key={e.cle} className={e.etat}>
                <span className="nom-fichier">{e.nom}</span>
                <span>
                  {e.etat === 'attente' && 'En attente'}
                  {e.etat === 'envoi' && 'Lecture en cours…'}
                  {e.etat === 'refuse' && `Non déposée : ${e.message}`}
                  {e.etat === 'depose' && <a href={lienFacture(e.id!)}>{e.message}</a>}
                </span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </section>
  )
}
