import assert from 'node:assert/strict'
import { test } from 'node:test'
import { attendreReveil } from './reveil.ts'

function echoueDAbord(echecs: number) {
  let appels = 0
  return { action: async () => { if (appels++ < echecs) throw new Error('endormie'); return 'prête' }, appels: () => appels }
}

test("réessaie jusqu'au réveil", async () => {
  const api = echoueDAbord(3)
  assert.equal(await attendreReveil(api.action, () => true, { limite: 1000, pause: 1 }), 'prête')
  assert.equal(api.appels(), 4)
})

test("une vraie erreur n'est pas répétée", async () => {
  const api = echoueDAbord(3)
  await assert.rejects(attendreReveil(api.action, () => false, { limite: 1000, pause: 1 }), /endormie/)
  assert.equal(api.appels(), 1)
})

test('abandonne après la limite', async () => {
  await assert.rejects(attendreReveil(echoueDAbord(1e9).action, () => true, { limite: 30, pause: 5 }), /endormie/)
})
