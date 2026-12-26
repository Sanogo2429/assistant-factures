# Assistant factures

Lit les factures fournisseurs d'une PME, les compare aux bons de commande et signale les erreurs.
Un humain valide avant l'export.

> **Projet en cours de construction.** Le lancement complet avec docker-compose arrivera à la dernière étape.

## Lancer en développement

1. La première fois, préparez `.env` (voir « Base de données »).
2. Démarrez PostgreSQL : `docker compose up -d postgres`.
3. Dans Visual Studio, ouvrez `backend/AssistantFactures.sln`, choisissez **Lecture.Api** et **Factures.Api**
   comme projets de démarrage, puis appuyez sur F5 (ports 5002 et 5001).
4. Dans un terminal, depuis `frontend/` (Node 22.18 ou plus) :

   ```
   npm install
   npm run dev
   ```

5. Ouvrez http://localhost:5173.

L'adresse de l'API est dans `frontend/.env.development` (`VITE_API_URL`). Pour la changer sur votre PC seulement,
créez `frontend/.env.development.local`. Factures.Api n'accepte que l'adresse de React réglée dans `Cors:Origine`.

Autres commandes de `frontend/` : `npm test` et `npm run build`.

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

## Lecture des factures

- **LecteurLocal** (par défaut) lit le texte des PDF. Rien ne sort du PC. Il ne lit ni les scans ni les photos :
  leurs champs restent vides, à compléter à la main.
- **LecteurClaude** complète LecteurLocal avec l'API Anthropic. Il ne sert que si `.env` contient
  **à la fois** `LECTEUR=Claude` et `ANTHROPIC_API_KEY`. L'API est payante.
  **Il n'a été testé qu'avec des réponses simulées, jamais avec une vraie clé.**

| Réglage | Documents envoyés à Anthropic |
|---|---|
| `LECTEUR=Local` (par défaut) | **Aucun.** Rien ne quitte le PC, même si une clé existe. |
| `LECTEUR=Claude` | Scans, photos, et PDF où LecteurLocal laisse vide un champ obligatoire (fournisseur, numéro, date, HT, TVA ou TTC). |

Les valeurs lues par LecteurLocal sont gardées, LecteurClaude remplit les vides. Si les deux se contredisent,
le champ reste vide. Si l'API Anthropic est en panne, le dépôt est refusé et peut être refait plus tard.

Mesurer la lecture sur les 30 fausses factures, depuis `backend/` :

```
dotnet run --project outils/MesureLecture -- ../donnees-test
```

Résultat de LecteurLocal (un champ faux est plus grave qu'un champ vide) :

| Factures | Justes | Faux | Vides |
|---|---|---|---|
| Modèles A et B, utilisés pour écrire les règles (18) | 100 % | 0 % | 0 % |
| **Modèle C, jamais utilisé pour les règles (9)** | **16 %** | **0 %** | **84 %** |
| Scans (3) | 0 % | 0 % | 100 % |

Le modèle C est le seul indice de ce que donnerait une facture inconnue. N'adaptez pas les règles à ce modèle :
son score ne voudrait plus rien dire.

L'outil lit les variables d'environnement, pas `.env`. Pour recréer les factures (Windows seulement) :
`dotnet run --project outils/GenerateurFactures -- ../donnees-test`.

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
