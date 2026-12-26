/**
 * Lit un montant tapé à la main : « 1 234,56 » ou « 1234.56 ».
 * Renvoie null si le champ est vide, et undefined si le texte n'est pas un montant sûr :
 * « 1,234 » est refusé, car il peut vouloir dire 1234 ou 1,23.
 */
export function lireMontant(texte: string): number | null | undefined {
  const compact = texte.replace(/\s/g, '').replace(/€$/, '').replace(',', '.')
  if (compact === '') return null
  // 13 chiffres au plus avant la virgule : au-delà, JavaScript arrondit.
  return /^-?\d{1,13}(\.\d{1,2})?$/.test(compact) ? Number(compact) : undefined
}

/** Montant à mettre dans un champ modifiable : « 1234,50 ». */
export function montantModifiable(montant: number | null): string {
  return montant === null ? '' : montant.toFixed(2).replace('.', ',')
}

const euros = new Intl.NumberFormat('fr-FR', { style: 'currency', currency: 'EUR' })

export function afficherMontant(montant: number | null): string {
  return montant === null ? '—' : euros.format(montant)
}
