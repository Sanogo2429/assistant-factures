import assert from 'node:assert/strict'
import { existsSync, readFileSync } from 'node:fs'
import { test } from 'node:test'
import { afficherInstant, imageExemple, resumerDepot } from './affichage.ts'

test("les heures sont celles de Paris, quel que soit le réglage de l'ordinateur", () => {
  assert.equal(afficherInstant('2026-12-26T23:53:00Z'), '27/12/2026 00:53')
  assert.equal(afficherInstant('2026-07-14T22:30:00Z'), '15/07/2026 00:30')
})

test('le résumé du dépôt annonce les alertes', () => {
  assert.equal(resumerDepot(0), 'déposée, aucune alerte')
  assert.equal(resumerDepot(1), 'déposée, 1 alerte')
  assert.equal(resumerDepot(7), 'déposée, 7 alertes')
})

test('chaque facture de la démo a son image, et son PDF dans le conteneur', () => {
  const racine = new URL('../../../', import.meta.url)
  const casUsage = 'backend/src/Factures/Factures.Application/CasUsage/'
  const code = ['OuvrirDemo.cs', 'DeposerExemple.cs'].map(f => readFileSync(new URL(casUsage + f, racine), 'utf8')).join()
  const conteneur = readFileSync(new URL('.dockerignore', racine), 'utf8')
  const factures = new Set(code.match(/facture-\d\d\.pdf/g))
  assert.equal(factures.size, 11)
  for (const nom of factures) {
    assert.ok(existsSync(new URL('frontend/public' + imageExemple(nom), racine)), `image de ${nom}`)
    assert.ok(conteneur.includes(nom), `${nom} dans .dockerignore`)
  }
})
