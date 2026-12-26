import type { ReactNode } from 'react'
import { ErreurApi, messageErreur } from '../api/client.ts'

export function Chargement({ children }: { children: ReactNode }) {
  return <p className="attente" role="status">{children}</p>
}

/** Erreur annoncée aux lecteurs d'écran, avec une action facultative pour en sortir. */
export function MessageErreur({ erreur, children }: { erreur: unknown; children?: ReactNode }) {
  const details = erreur instanceof ErreurApi ? erreur.details : []
  return (
    <div className="message erreur" role="alert">
      <p>{messageErreur(erreur)}</p>
      {details.length > 0 && <ul>{details.map(d => <li key={d}>{d}</li>)}</ul>}
      {children}
    </div>
  )
}
