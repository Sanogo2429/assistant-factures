import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import { test } from 'node:test'
import { estSimulable, LECTURE_SIMULEE } from './simulation.ts'

test('la simulation donne exactement les bonnes réponses de facture-04', () => {
  const adresse = new URL('../../../donnees-test/bonnes-reponses.json', import.meta.url)
  const contenu = JSON.parse(readFileSync(adresse, 'utf8'))
  const factures: Record<string, unknown>[] = Array.isArray(contenu) ? contenu : contenu.factures
  const attendue = factures.find(f => f.fichier === 'facture-04.pdf')
  assert.ok(attendue)
  for (const [champ, valeur] of Object.entries(LECTURE_SIMULEE)) assert.equal(valeur, attendue[champ], champ)
  assert.equal(Object.keys(LECTURE_SIMULEE).length, 7)
})

test('la simulation est réservée à facture-04, en démo', () => {
  assert.equal(estSimulable(true, 'facture-04.pdf'), true)
  assert.equal(estSimulable(true, 'facture-16.pdf'), false)
  assert.equal(estSimulable(false, 'facture-04.pdf'), false)
})
