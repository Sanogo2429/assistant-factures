import assert from 'node:assert/strict'
import { test } from 'node:test'
import { lireMontant, montantModifiable } from './montants.ts'

test('les écritures courantes sont acceptées', () => {
  for (const texte of ['1234,56', '1234.56', '1 234,56', '1\u202f234,56 €']) {
    assert.equal(lireMontant(texte), 1234.56)
  }
  assert.equal(lireMontant('100'), 100)
  assert.equal(lireMontant('-50,5'), -50.5)
})

test('un champ vide donne null, un texte douteux donne undefined', () => {
  assert.equal(lireMontant('  '), null)
  for (const texte of ['1,234', '1.234,56', 'abc', '10,', '1e5', '12345678901234']) {
    assert.equal(lireMontant(texte), undefined, texte)
  }
})

test('un montant affiché puis relu ne change pas', () => {
  for (const montant of [0, 0.1, 1120, 890.75, -12.3, 9999999999999.99]) {
    assert.equal(lireMontant(montantModifiable(montant)), montant)
  }
  assert.equal(montantModifiable(null), '')
})
