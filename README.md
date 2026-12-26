# Assistant factures

Lit les factures fournisseurs d'une PME, les compare aux bons de commande et signale les erreurs.
Un humain valide avant l'export.

> **Projet en cours de construction.** Les instructions de lancement arriveront avec docker-compose.

## À savoir avant de l'utiliser

**Il n'y a pas de connexion utilisateur.** Toute personne qui accède à l'application voit et valide
tout, et on ne sait pas qui a validé une facture. N'utilisez donc que de **fausses factures**.

## Base de données

1. Copiez `.env.example` en `.env` et choisissez un mot de passe. Ce fichier ne va jamais dans Git.
2. Démarrez PostgreSQL : `docker compose up -d postgres` (port 5434, accessible depuis ce PC seulement).

Les tests d'Infrastructure utilisent ce PostgreSQL : ils créent leur propre base, puis la suppriment.

Pour ajouter une migration, depuis `backend/` :

```
dotnet tool restore
dotnet ef migrations add NomDeLaMigration -p src/Factures/Factures.Infrastructure -s src/Factures/Factures.Api -o Persistance/Migrations
```

## Version de .NET

Le projet utilise **.NET 9**, pour rester compatible avec Visual Studio 2022 (17.13).
.NET 9 **n'est plus supporté depuis novembre 2026** : il ne reçoit plus de correctifs de sécurité.
Une migration vers **.NET 10** est prévue ; elle demande Visual Studio 2026.

Le fichier `backend/global.json` fixe le SDK 9.0.203. Lancez les commandes `dotnet` depuis `backend/`.

## Limites connues

- **Pas de contrôle du cumul sur un bon de commande.** Chaque facture est comparée seule à son bon.
  Deux factures de numéros différents, chacune du montant total du bon, passent sans alerte.
  À l'inverse, une commande facturée en plusieurs fois donne toujours une alerte d'écart.
- **Une décision est définitive.** Une facture validée ou rejetée ne peut être ni modifiée ni rouverte.
