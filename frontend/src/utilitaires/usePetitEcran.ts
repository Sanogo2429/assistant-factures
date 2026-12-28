import { useSyncExternalStore } from 'react'

// Même largeur que dans styles.css.
const requete = matchMedia('(max-width: 900px)')

function suivre(prevenir: () => void) {
  requete.addEventListener('change', prevenir)
  return () => requete.removeEventListener('change', prevenir)
}

export function usePetitEcran(): boolean {
  return useSyncExternalStore(suivre, () => requete.matches)
}
