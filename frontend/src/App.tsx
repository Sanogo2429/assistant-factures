import { useEffect, useState } from 'react'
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

  return (
    <>
      <header className="entete">
        <a href="#/">Assistant factures</a>
      </header>
      <main>
        {route.page === 'detail'
          ? <Detail key={route.id} id={route.id} />
          : <Liste statut={route.statut} />}
      </main>
    </>
  )
}
