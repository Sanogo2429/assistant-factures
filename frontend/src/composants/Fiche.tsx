import { useEffect, useRef, useState, type FormEvent, type ReactNode } from 'react'
import { flushSync } from 'react-dom'
import { api, DEMO, ErreurApi } from '../api/client.ts'
import type { Champ, DonneesFacture, FactureDetail } from '../api/types.ts'
import { saisieEnCours } from '../routes.ts'
import { afficherInstant, LIBELLES_STATUT, pluriel } from '../utilitaires/affichage.ts'
import { alertesDuChamp, titreSignales } from '../utilitaires/alertes.ts'
import { lireMontant, montantModifiable } from '../utilitaires/montants.ts'
import { estSimulable, LECTURE_SIMULEE } from '../utilitaires/simulation.ts'
import { DialogueDecision, type Decision } from './DialogueDecision.tsx'
import { MessageErreur } from './Messages.tsx'

type NomChamp = keyof DonneesFacture
type Saisie = Record<NomChamp, string>

interface DescriptionChamp {
  nom: NomChamp
  alerte: Champ
  libelle: string
  aide?: string
  type: 'texte' | 'date' | 'montant'
}

const CHAMPS: DescriptionChamp[] = [
  { nom: 'fournisseur', alerte: 'Fournisseur', libelle: 'Fournisseur', type: 'texte' },
  { nom: 'numero', alerte: 'Numero', libelle: 'Numéro de facture', type: 'texte' },
  { nom: 'date', alerte: 'Date', libelle: 'Date de la facture', aide: "pas l'échéance", type: 'date' },
  { nom: 'numeroBonCommande', alerte: 'BonCommande', libelle: 'Bon de commande', type: 'texte' },
  { nom: 'montantHt', alerte: 'MontantHt', libelle: 'Montant HT (€)', type: 'montant' },
  { nom: 'montantTva', alerte: 'MontantTva', libelle: 'Montant TVA (€)', type: 'montant' },
  { nom: 'montantTtc', alerte: 'MontantTtc', libelle: 'Montant TTC (€)', type: 'montant' },
]

/** Délai entre deux champs remplis par la simulation. */
const PAUSE_SIMULATION = 400

const MONTANT_INVALIDE = 'Montant non compris. Écrivez par exemple 1234,56.'

function versSaisie(d: DonneesFacture): Saisie {
  return {
    fournisseur: d.fournisseur ?? '',
    numero: d.numero ?? '',
    date: d.date ?? '',
    numeroBonCommande: d.numeroBonCommande ?? '',
    montantHt: montantModifiable(d.montantHt),
    montantTva: montantModifiable(d.montantTva),
    montantTtc: montantModifiable(d.montantTtc),
  }
}

interface Props {
  facture: FactureDetail
  /** Sur petit écran, le document se place dans la fiche, après les champs signalés. */
  documentIntegre: ReactNode
  onChange: (facture: FactureDetail) => void
  onRecharger: () => void
}

export function Fiche({ facture, documentIntegre, onChange, onRecharger }: Props) {
  const [saisie, setSaisie] = useState(() => versSaisie(facture.donnees))
  const [erreur, setErreur] = useState<unknown>(null)
  const [conflit, setConflit] = useState<unknown>(null)
  const [succes, setSucces] = useState('')
  const [occupe, setOccupe] = useState(false)
  const [decision, setDecision] = useState<Decision | null>(null)
  // Simulation de la lecture par IA, en démo : rang du prochain champ à remplir.
  const [rang, setRang] = useState<number | null>(null)
  const [simulee, setSimulee] = useState(false)
  const zoneMessages = useRef<HTMLDivElement>(null)
  const titre = useRef<HTMLHeadingElement>(null)

  // Au clavier ou au lecteur d'écran, on part du titre de la nouvelle page.
  useEffect(() => titre.current?.focus({ preventScroll: true }), [])

  // Nouvelle version (enregistrée ou rechargée) : la saisie repart de ce que contient la base.
  useEffect(() => {
    setSaisie(versSaisie(facture.donnees))
    setConflit(null)
    setErreur(null)
    setRang(null)
  }, [facture])

  useEffect(() => {
    if (rang === null) return
    const minuterie = setTimeout(() => {
      const { nom } = CHAMPS[rang]!
      setSaisie(s => ({ ...s, [nom]: versSaisie(LECTURE_SIMULEE)[nom] }))
      setRang(rang + 1 < CHAMPS.length ? rang + 1 : null)
    }, PAUSE_SIMULATION)
    return () => clearTimeout(minuterie)
  }, [rang])

  const modifiable = facture.statut === 'AVerifier'
  const reference = versSaisie(facture.donnees)
  const modifiee = CHAMPS.some(c => saisie[c.nom] !== reference[c.nom])
  const invalides = CHAMPS.filter(c => c.type === 'montant' && lireMontant(saisie[c.nom]) === undefined)
  const simulable = estSimulable(DEMO, facture.nomFichier)
  const simulationEnCours = rang !== null
  const dejaRemplie = CHAMPS.every(c => saisie[c.nom] === versSaisie(LECTURE_SIMULEE)[c.nom])
  const peutSimuler = !occupe && !simulationEnCours && !dejaRemplie
  const surLeFichier = facture.alertes.filter(a => a.champ === null)
  const incomplete = facture.alertes.some(a => a.type === 'ChampManquant')

  useEffect(() => {
    if (!modifiee) return
    const retenir = (e: BeforeUnloadEvent) => e.preventDefault()
    window.addEventListener('beforeunload', retenir)
    saisieEnCours.active = true
    return () => {
      window.removeEventListener('beforeunload', retenir)
      saisieEnCours.active = false
    }
  }, [modifiee])

  /** Un conflit propose de recharger ; les autres erreurs sont renvoyées à l'appelant. */
  function traiterConflit(e: unknown): boolean {
    if (!(e instanceof ErreurApi) || e.statut !== 409) return false
    setConflit(e)
    zoneMessages.current?.focus()
    return true
  }

  /** Remplit la saisie avec des valeurs écrites à l'avance. Rien n'est envoyé : le visiteur doit enregistrer. */
  function simuler() {
    if (!peutSimuler) return
    setSucces('')
    setSimulee(true)
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) setSaisie(versSaisie(LECTURE_SIMULEE))
    else setRang(0)
  }

  async function enregistrer(e: FormEvent) {
    e.preventDefault()
    if (occupe || simulationEnCours || !modifiee) return
    setSucces('')
    if (invalides.length > 0) {
      document.getElementById(invalides[0]!.nom)?.focus()
      return
    }

    setOccupe(true)
    setErreur(null)
    try {
      onChange(await api.corriger(facture.id, facture.version, {
        fournisseur: saisie.fournisseur.trim() || null,
        numero: saisie.numero.trim() || null,
        date: saisie.date || null,
        numeroBonCommande: saisie.numeroBonCommande.trim() || null,
        montantHt: lireMontant(saisie.montantHt) ?? null,
        montantTva: lireMontant(saisie.montantTva) ?? null,
        montantTtc: lireMontant(saisie.montantTtc) ?? null,
      }))
      setSucces('Modifications enregistrées. Les alertes ont été recalculées.')
    } catch (e) {
      if (!traiterConflit(e)) setErreur(e)
    } finally {
      setOccupe(false)
    }
  }

  async function confirmer(motif: string) {
    try {
      onChange(decision === 'valider'
        ? await api.valider(facture.id, facture.version, motif || null)
        : await api.rejeter(facture.id, facture.version, motif))
      setSucces(decision === 'valider' ? 'Facture validée.' : 'Facture rejetée.')
    } catch (e) {
      if (!traiterConflit(e)) throw e
    }
    // La fenêtre doit être fermée avant : elle bloque le focus sur le reste de la page.
    flushSync(() => setDecision(null))
    zoneMessages.current?.focus()
  }

  const blocage = modifiee
    ? 'Enregistrez vos modifications avant de valider ou de rejeter.'
    : incomplete ? 'Complétez les champs manquants pour pouvoir valider.' : ''
  const peutDecider = !modifiee && !occupe && !simulationEnCours && conflit === null
  const peutValider = peutDecider && !incomplete

  // D'après les alertes du serveur, et non la saisie : un champ ne change pas de place pendant qu'on le remplit.
  const signales = CHAMPS.filter(c => facture.alertes.some(a => a.champ === c.alerte))
  const autres = CHAMPS.filter(c => !signales.includes(c))

  const champ = (c: DescriptionChamp) => {
    const messages = alertesDuChamp(facture.alertes, c.alerte, saisie[c.nom]).map(a => a.message)
    const invalide = invalides.includes(c)
    const enAlerte = messages.length > 0 || invalide
    return (
      <div key={c.nom} className={enAlerte ? 'champ en-alerte' : 'champ'}>
        <label htmlFor={c.nom}>
          {c.libelle}{c.aide && <span className="aide"> ({c.aide})</span>}
        </label>
        <input
          id={c.nom}
          type={c.type === 'date' ? 'date' : 'text'}
          inputMode={c.type === 'montant' ? 'decimal' : undefined}
          maxLength={c.type === 'texte' ? 200 : undefined}
          autoComplete="off"
          value={saisie[c.nom]}
          readOnly={!modifiable || occupe || simulationEnCours}
          aria-invalid={enAlerte || undefined}
          aria-describedby={enAlerte ? `${c.nom}-messages` : undefined}
          onChange={e => setSaisie({ ...saisie, [c.nom]: e.target.value })}
        />
        {enAlerte && (
          <ul id={`${c.nom}-messages`}>
            {invalide && <li>{MONTANT_INVALIDE}</li>}
            {messages.map(m => <li key={m}>{m}</li>)}
          </ul>
        )}
      </div>
    )
  }

  return (
    <section className="fiche">
      <a href="#/">← Retour à la liste</a>
      <h1 ref={titre} tabIndex={-1}>{facture.donnees.fournisseur ?? 'Fournisseur non lu'}</h1>
      <p className="resume">
        <span className={`etiquette ${facture.statut}`}>{LIBELLES_STATUT[facture.statut]}</span>
        {facture.alertes.length > 0
          ? <span className="etiquette alerte">{pluriel(facture.alertes.length, 'alerte')}</span>
          : <span>Aucune alerte</span>}
        <span>Déposée le {afficherInstant(facture.deposeeLe)}</span>
      </p>
      {documentIntegre !== null && (
        <button type="button" onClick={() => document.getElementById('document')?.scrollIntoView()}>
          Voir le document
        </button>
      )}

      <div ref={zoneMessages} tabIndex={-1} className="messages">
        {conflit !== null && (
          <MessageErreur erreur={conflit}>
            {modifiee && <p>Vos modifications non enregistrées seront perdues : notez-les si besoin.</p>}
            <button type="button" onClick={onRecharger}>Recharger la facture</button>
          </MessageErreur>
        )}
        {erreur !== null && <MessageErreur erreur={erreur} />}
        <div role="status">{succes && !modifiee && <p className="message succes">{succes}</p>}</div>
      </div>

      {surLeFichier.map(a => <p key={a.type} className="message attention">{a.message}</p>)}

      {!modifiable && (
        <dl className="decision">
          <dt>Décision</dt>
          <dd>{LIBELLES_STATUT[facture.statut]} le {afficherInstant(facture.decideeLe!)}</dd>
          <dt>Motif</dt>
          <dd>{facture.motif ?? 'Aucun'}</dd>
        </dl>
      )}

      {simulable && (modifiable || simulee) && (
        <section className="simulation" aria-label="Simulation de la lecture par IA">
          <span className="etiquette">Simulation</span>
          <p>
            Exemple préparé à l'avance. La lecture par IA est codée, mais pas encore activée dans cette démo.
          </p>
          {modifiable && (
            <button type="button" aria-disabled={!peutSimuler} onClick={simuler}>
              {simulationEnCours ? 'Simulation en cours…' : 'Simuler la lecture par IA'}
            </button>
          )}
          <p role="status">
            {simulee && !simulationEnCours && modifiee && 'Vérifiez les champs avec le document, puis cliquez sur Enregistrer.'}
          </p>
        </section>
      )}

      <form onSubmit={e => void enregistrer(e)} noValidate>
        {documentIntegre === null
          ? CHAMPS.map(champ)
          : (
            <>
              {signales.length > 0 && <h2>{titreSignales(facture.statut, facture.alertes.length)}</h2>}
              {signales.map(champ)}
              {documentIntegre}
              {signales.length > 0 && autres.length > 0 && <h2>Autres champs</h2>}
              {autres.map(champ)}
            </>
          )}

        {modifiable && (
          <>
            <p className="aide" id="blocage" role="status">{blocage}</p>
            <div className="actions">
              <button type="submit" aria-disabled={occupe || simulationEnCours || !modifiee}>
                {occupe ? 'Enregistrement…' : 'Enregistrer'}
              </button>
              <button
                type="button"
                className="principal"
                aria-disabled={!peutValider}
                aria-describedby="blocage"
                onClick={() => { if (peutValider) setDecision('valider') }}
              >
                Valider
              </button>
              <button
                type="button"
                className="danger"
                aria-disabled={!peutDecider}
                aria-describedby="blocage"
                onClick={() => { if (peutDecider) setDecision('rejeter') }}
              >
                Rejeter
              </button>
            </div>
          </>
        )}
      </form>

      {decision && (
        <DialogueDecision
          decision={decision}
          alertes={facture.alertes}
          onConfirmer={confirmer}
          onFermer={() => setDecision(null)}
        />
      )}
    </section>
  )
}
