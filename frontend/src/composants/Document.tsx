import { memo, useRef, useState, type MouseEvent } from 'react'
import { flushSync } from 'react-dom'
import { api, DEMO } from '../api/client.ts'
import { imageExemple } from '../utilitaires/affichage.ts'

/** Mémorisé : enregistrer la fiche ne doit pas recharger le document ni perdre la page affichée. */
export const Document = memo(function Document({ id, nom, type }: { id: string; nom: string; type: string }) {
  const adresse = api.adresseDocument(id)
  // Les iPhone n'affichent pas les PDF dans une page. Les factures de la démo existent donc aussi en image.
  const image = DEMO ? imageExemple(nom) : type.startsWith('image/') ? adresse : null
  return (
    <section className="document" id="document" aria-label="Document d'origine">
      <p>
        <span className="nom-fichier">{nom}</span>{' '}
        <a href={adresse} target="_blank" rel="noreferrer">
          {type === 'application/pdf' ? 'Ouvrir le PDF' : "Ouvrir l'image"}
        </a>
      </p>
      {image === null
        ? <iframe src={adresse} title={`Facture ${nom}`} />
        : <ImageZoomable adresse={image} description={`Facture ${nom}`} />}
    </section>
  )
})

function ImageZoomable({ adresse, description }: { adresse: string; description: string }) {
  const [agrandie, setAgrandie] = useState(false)
  const cadre = useRef<HTMLDivElement>(null)

  /** Agrandit autour du point touché. */
  function toucher(e: MouseEvent<HTMLImageElement>) {
    const image = e.currentTarget.getBoundingClientRect()
    const x = (e.clientX - image.left) / image.width
    const y = (e.clientY - image.top) / image.height
    flushSync(() => setAgrandie(!agrandie))
    const zone = cadre.current!
    zone.scrollTo(x * zone.scrollWidth - zone.clientWidth / 2, y * zone.scrollHeight - zone.clientHeight / 2)
  }

  return (
    <>
      <button type="button" className="zoom" onClick={() => setAgrandie(!agrandie)}>
        {agrandie ? 'Réduire' : 'Agrandir'}
      </button>
      {/* Focalisable : les flèches du clavier font défiler l'image agrandie. */}
      <div ref={cadre} className={agrandie ? 'cadre agrandie' : 'cadre'} tabIndex={0} role="region" aria-label="Image du document">
        <img src={adresse} alt={description} onClick={toucher} />
      </div>
    </>
  )
}
