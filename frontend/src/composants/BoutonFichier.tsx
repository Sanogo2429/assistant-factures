import { useRef } from 'react'

interface Props {
  libelle: string
  accepte: string
  plusieurs?: boolean
  principal?: boolean
  occupe?: boolean
  onChoisir: (fichiers: File[]) => void
}

/** Vrai bouton, donc utilisable au clavier, qui ouvre le choix de fichiers. */
export function BoutonFichier({ libelle, accepte, plusieurs, principal, occupe, onChoisir }: Props) {
  const champ = useRef<HTMLInputElement>(null)
  return (
    <>
      <button
        type="button"
        className={principal ? 'principal' : undefined}
        aria-disabled={occupe}
        onClick={() => { if (!occupe) champ.current?.click() }}
      >
        {libelle}
      </button>
      <input
        ref={champ}
        type="file"
        hidden
        accept={accepte}
        multiple={plusieurs}
        onChange={e => {
          const fichiers = [...e.target.files ?? []]
          // Permet de rechoisir le même fichier après une erreur.
          e.target.value = ''
          if (fichiers.length > 0) onChoisir(fichiers)
        }}
      />
    </>
  )
}
