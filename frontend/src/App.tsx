import { useEffect, useState } from 'react'
import { DEMO } from './api/client.ts'
import { Demo } from './composants/Demo.tsx'
import { Detail } from './pages/Detail.tsx'
import { Liste } from './pages/Liste.tsx'
import { lireRoute, saisieEnCours } from './routes.ts'

export function App() {
  const [route, setRoute] = useState(() => lireRoute(location.hash))

  useEffect(() => {
    let courante = location.hash
    const suivre = () => {
      // Couvre les liens et le bouton Précédent du navigateur.
      if (saisieEnCours.active && !confirm('Quitter sans enregistrer vos modifications ?')) {
        history.pushState(null, '', courante || '#/')
        return
      }
      courante = location.hash
      setRoute(lireRoute(location.hash))
      window.scrollTo(0, 0)
    }
    window.addEventListener('hashchange', suivre)
    return () => window.removeEventListener('hashchange', suivre)
  }, [])

  const page = route.page === 'detail'
    ? <Detail key={route.id} id={route.id} />
    : <Liste statut={route.statut} />

  return (
    <>
      <header className="entete">
        <a href="#/">Assistant factures</a>
      </header>
      {DEMO
        ? <Demo guide={route.page === 'liste'}>{page}</Demo>
        : <main>{page}</main>}
    </>
  )
}
