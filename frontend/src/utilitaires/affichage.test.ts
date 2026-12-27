import assert from 'node:assert/strict'
import { test } from 'node:test'
import { afficherInstant } from './affichage.ts'

test("les heures sont celles de Paris, quel que soit le réglage de l'ordinateur", () => {
  assert.equal(afficherInstant('2026-12-26T23:53:00Z'), '27/12/2026 00:53')
  assert.equal(afficherInstant('2026-07-14T22:30:00Z'), '15/07/2026 00:30')
})
