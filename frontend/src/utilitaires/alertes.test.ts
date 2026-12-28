import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { Alerte } from '../api/types.ts'
import { actualiserAlertes, alertesDuChamp, titreSignales } from './alertes.ts'

const alertes: Alerte[] = [
  { type: 'ChampManquant', champ: 'Numero', message: 'Le numéro de facture est manquant.' },
  { type: 'BonAbsent', champ: 'BonCommande', message: "Aucun bon de commande n'est indiqué." },
  { type: 'TotalIncoherent', champ: 'MontantTtc', message: 'HT + TVA différent du TTC.' },
  { type: 'FichierDejaDepose', champ: null, message: 'Ce fichier a déjà été déposé.' },
]
const types = (champ: Alerte['champ'] & string, saisie: string) =>
  alertesDuChamp(alertes, champ, saisie).map(a => a.type)

test('« est manquant » disparaît dès que le champ est rempli, et revient si on le vide', () => {
  assert.deepEqual(types('Numero', ''), ['ChampManquant'])
  assert.deepEqual(types('Numero', '   '), ['ChampManquant'])
  assert.deepEqual(types('Numero', 'F'), [])
  assert.deepEqual(types('BonCommande', 'BC-1'), [])
})

test('les autres alertes restent affichées pendant la saisie', () => {
  assert.deepEqual(types('MontantTtc', '120,00'), ['TotalIncoherent'])
})

test('le titre des champs signalés change quand la facture est traitée', () => {
  assert.equal(titreSignales('AVerifier', 2), 'À vérifier en premier')
  assert.equal(titreSignales('Validee', 1), 'Alerte signalée')
  assert.equal(titreSignales('Rejetee', 2), 'Alertes signalées')
})

test("le résumé du dépôt reprend le nombre d'alertes du serveur", () => {
  const envois = [
    { nom: 'a.pdf', id: 'A', alertes: 0 },
    { nom: 'refuse.pdf' },
    { nom: 'b.pdf', id: 'B', alertes: 1 },
    { nom: 'inconnu.pdf', id: 'C', alertes: 2 },
  ]
  const factures = [{ id: 'A', alertes: alertes.slice(0, 1) }, { id: 'B', alertes: [] }]
  assert.deepEqual(actualiserAlertes(envois, factures).map(e => e.alertes), [1, undefined, 0, 2])
})
