# Assistant factures

Lit les factures fournisseurs d'une PME, les compare aux bons de commande et signale les erreurs.
Un humain valide avant l'export.

> **Projet en cours de construction.** Les instructions de lancement arriveront avec docker-compose.

## À savoir avant de l'utiliser

**Il n'y a pas de connexion utilisateur.** Toute personne qui accède à l'application voit et valide
tout, et on ne sait pas qui a validé une facture. N'utilisez donc que de **fausses factures**.

## Limites connues

- **Pas de contrôle du cumul sur un bon de commande.** Chaque facture est comparée seule à son bon.
  Deux factures de numéros différents, chacune du montant total du bon, passent sans alerte.
  À l'inverse, une commande facturée en plusieurs fois donne toujours une alerte d'écart.
- **Une décision est définitive.** Une facture validée ou rejetée ne peut être ni modifiée ni rouverte.
