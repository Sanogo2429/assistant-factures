import { useCallback, useContext, useEffect, useRef, useState } from 'react'
import { api, DEMO } from '../api/client.ts'
import type { FactureResume, Statut } from '../api/types.ts'
import { useChargement } from '../api/useChargement.ts'
import { BoutonFichier } from '../composants/BoutonFichier.tsx'
import { Depot } from '../composants/Depot.tsx'
import { Exemples } from '../composants/Exemples.tsx'
import { Chargement, MessageErreur } from '../composants/Messages.tsx'
import { Recommencer } from '../composants/recommencer.ts'
import { FILTRES, lienFacture } from '../routes.ts'
import { afficherDate, afficherInstant, LIBELLES_STATUT, pluriel } from '../utilitaires/affichage.ts'
import { afficherMontant } from '../utilitaires/montants.ts'

type Retour = { type: 'succes'; texte: string } | { type: 'erreur'; erreur: unknown } | null

const LISTE_VIDE: Record<Statut | 'toutes', string> = {
  AVerifier: 'Aucune facture à vérifier. Déposez des factures pour commencer.',
  Validee: 'Aucune facture validée pour le moment.',
  Rejetee: 'Aucune facture rejetée pour le moment.',
  toutes: 'Aucune facture. Déposez des factures pour commencer.',
}

const LISTE_VIDE_DEMO: typeof LISTE_VIDE = {
  ...LISTE_VIDE,
  AVerifier: 'Aucune facture à vérifier. Recommencez la démo pour retrouver les factures de départ, '
    + 'ou déposez un exemple ci-dessous.',
  toutes: 'Votre espace est vide. Recommencez la démo pour retrouver les factures de départ, '
    + 'ou déposez un exemple ci-dessous.',
}

export function Liste({ statut }: { statut: Statut | null }) {
  const charger = useCallback((signal: AbortSignal) => api.lister(statut, signal), [statut])
  const { etat, recharger } = useChargement(charger)
  const [retour, setRetour] = useState<Retour>(null)
  const [occupe, setOccupe] = useState(false)
  const [importsFaits, setImportsFaits] = useState(0)

  const recommencer = useContext(Recommencer)
  const titre = useRef<HTMLHeadingElement>(null)

  useEffect(() => {
    document.title = 'Factures - Assistant factures'
    titre.current?.focus({ preventScroll: true })
  }, [])

  async function executer(action: () => Promise<string>) {
    setOccupe(true)
    setRetour(null)
    try {
      setRetour({ type: 'succes', texte: await action() })
    } catch (erreur) {
      setRetour({ type: 'erreur', erreur })
    } finally {
      setOccupe(false)
    }
  }

  const importer = (fichier: File) => executer(async () => {
    const { ajoutes, misAJour } = await api.importerBons(fichier)
    recharger()
    setImportsFaits(n => n + 1)
    return `Bons de commande : ${pluriel(ajoutes, 'ajouté')}, ${misAJour} mis à jour. Les alertes ont été recalculées.`
  })

  const exporter = () => executer(async () => {
    const { nom, contenu } = await api.exporter()
    const adresse = URL.createObjectURL(contenu)
    const lien = document.createElement('a')
    lien.href = adresse
    lien.download = nom
    lien.click()
    URL.revokeObjectURL(adresse)
    return `Les factures validées sont dans le fichier ${nom}.`
  })

  return (
    <>
      <div className="titre">
        <h1 ref={titre} tabIndex={-1}>Factures</h1>
        <div className="actions">
          {!DEMO && (
            <BoutonFichier
              libelle="Importer des bons (CSV)"
              accepte=".csv"
              occupe={occupe}
              onChoisir={([fichier]) => void importer(fichier!)}
            />
          )}
          <button type="button" aria-disabled={occupe} onClick={() => { if (!occupe) void exporter() }}>
            Exporter<span className="long"> les validées</span> (CSV)
          </button>
        </div>
      </div>

      {retour?.type === 'erreur' && <MessageErreur erreur={retour.erreur} />}
      <div role="status">
        {retour?.type === 'succes' && <p className="message succes">{retour.texte}</p>}
      </div>

      {!DEMO && <Depot importsFaits={importsFaits} onDepose={recharger} />}

      <nav className="filtres" aria-label="Filtrer par statut">
        {FILTRES.map(f => (
          <a key={f.lien} href={f.lien} aria-current={f.statut === statut ? 'page' : undefined}>{f.libelle}</a>
        ))}
      </nav>

      {etat.type === 'chargement' && <Chargement>Chargement des factures…</Chargement>}
      {etat.type === 'erreur' && (
        <MessageErreur erreur={etat.erreur}>
          <button type="button" onClick={recharger}>Réessayer</button>
        </MessageErreur>
      )}
      {etat.type === 'pret' && (etat.valeur.length === 0
        ? (
          <div className="attente">
            <p>{(DEMO ? LISTE_VIDE_DEMO : LISTE_VIDE)[statut ?? 'toutes']}</p>
            {recommencer && (statut === 'AVerifier' || statut === null) && (
              <button type="button" className="principal" onClick={recommencer}>Recommencer la démo</button>
            )}
          </div>
        )
        : <Tableau factures={etat.valeur} statutConnu={statut !== null} />)}

      {DEMO && <Exemples liste={etat} onDepose={recharger} />}
    </>
  )
}

// Les rôles sont écrits en toutes lettres : sur téléphone, le CSS transforme le tableau en fiches
// et les navigateurs oublieraient sinon que c'est un tableau.
// Quand l'onglet donne déjà le statut, les fiches ne le répètent pas.
function Tableau({ factures, statutConnu }: { factures: FactureResume[]; statutConnu: boolean }) {
  return (
    <table className={statutConnu ? 'factures statut-connu' : 'factures'} role="table">
      <caption>{pluriel(factures.length, 'facture')}</caption>
      <thead role="rowgroup">
        <tr role="row">
          <th role="columnheader" scope="col">Fournisseur</th>
          <th role="columnheader" scope="col">Numéro</th>
          <th role="columnheader" scope="col">Date de la facture</th>
          <th role="columnheader" scope="col" className="nombre">TTC</th>
          <th role="columnheader" scope="col">Alertes</th>
          <th role="columnheader" scope="col">Statut</th>
          <th role="columnheader" scope="col">Déposée le</th>
        </tr>
      </thead>
      <tbody role="rowgroup">
        {factures.map(f => (
          <tr role="row" key={f.id}>
            <td role="cell" className="fournisseur">
              <a href={lienFacture(f.id)}>{f.fournisseur ?? 'Fournisseur non lu'}</a>
            </td>
            <td role="cell" className={f.numero === null ? 'numero vide' : 'numero'}>{f.numero ?? '—'}</td>
            <td role="cell" className={f.date === null ? 'date vide' : 'date'}>{afficherDate(f.date)}</td>
            <td role="cell" className={f.montantTtc === null ? 'nombre vide' : 'nombre'}>{afficherMontant(f.montantTtc)}</td>
            <td role="cell" className="alertes">
              {f.alertes.length === 0
                ? <>Aucune<span className="court"> alerte</span></>
                : <span className="etiquette alerte">{pluriel(f.alertes.length, 'alerte')}</span>}
            </td>
            <td role="cell" className="statut">
              <span className={`etiquette ${f.statut}`}>{LIBELLES_STATUT[f.statut]}</span>
            </td>
            <td role="cell" className="deposee">{afficherInstant(f.deposeeLe)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
