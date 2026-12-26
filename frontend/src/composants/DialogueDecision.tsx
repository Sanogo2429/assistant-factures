import { useLayoutEffect, useRef, useState, type FormEvent } from 'react'
import type { Alerte } from '../api/types.ts'
import { MessageErreur } from './Messages.tsx'

export type Decision = 'valider' | 'rejeter'

interface Props {
  decision: Decision
  alertes: Alerte[]
  onConfirmer: (motif: string) => Promise<void>
  onFermer: () => void
}

/** Confirme une décision définitive. Le motif n'est demandé que s'il est obligatoire. */
export function DialogueDecision({ decision, alertes, onConfirmer, onFermer }: Props) {
  const dialogue = useRef<HTMLDialogElement>(null)
  const [motif, setMotif] = useState('')
  const [motifManquant, setMotifManquant] = useState(false)
  const [erreur, setErreur] = useState<unknown>(null)
  const [occupe, setOccupe] = useState(false)
  const motifObligatoire = decision === 'rejeter' || alertes.length > 0

  // showModal garde le clavier dans la fenêtre. close() rend le focus au bouton d'origine, mais seulement
  // si la fenêtre est encore dans la page : d'où useLayoutEffect, nettoyé avant son retrait.
  useLayoutEffect(() => {
    const element = dialogue.current!
    element.showModal()
    return () => element.close()
  }, [])

  async function envoyer(e: FormEvent) {
    e.preventDefault()
    if (occupe) return
    if (motifObligatoire && motif.trim() === '') {
      setMotifManquant(true)
      document.getElementById('motif')?.focus()
      return
    }

    setOccupe(true)
    setErreur(null)
    try {
      await onConfirmer(motif.trim())
    } catch (e) {
      setErreur(e)
      setOccupe(false)
    }
  }

  return (
    <dialog
      ref={dialogue}
      aria-labelledby="titre-decision"
      onCancel={e => { e.preventDefault(); if (!occupe) onFermer() }}
    >
      <form onSubmit={e => void envoyer(e)} noValidate>
        <h2 id="titre-decision">{decision === 'valider' ? 'Valider la facture' : 'Rejeter la facture'}</h2>
        <p>Cette décision est définitive.</p>
        {decision === 'valider' && alertes.length > 0 && (
          <>
            <p>Vous validez malgré :</p>
            <ul>{alertes.map(a => <li key={a.type + a.champ}>{a.message}</li>)}</ul>
          </>
        )}
        {motifObligatoire && (
          <div className={motifManquant ? 'champ en-alerte' : 'champ'}>
            <label htmlFor="motif">Motif (obligatoire)</label>
            <textarea
              id="motif"
              rows={3}
              maxLength={1000}
              required
              value={motif}
              aria-invalid={motifManquant || undefined}
              aria-describedby={motifManquant ? 'motif-message' : undefined}
              onChange={e => { setMotif(e.target.value); setMotifManquant(false) }}
            />
            {motifManquant && <p id="motif-message">Indiquez un motif.</p>}
          </div>
        )}
        {erreur !== null && <MessageErreur erreur={erreur} />}
        <div className="actions">
          <button type="submit" className={decision === 'valider' ? 'principal' : 'danger'} aria-disabled={occupe}>
            {occupe ? 'Envoi…' : decision === 'valider' ? 'Valider la facture' : 'Rejeter la facture'}
          </button>
          <button type="button" aria-disabled={occupe} onClick={() => { if (!occupe) onFermer() }}>Annuler</button>
        </div>
      </form>
    </dialog>
  )
}
