# Assistant factures

Lit les factures fournisseurs d'une PME, les compare aux bons de commande et signale les erreurs.
Un humain vérifie et valide avant l'export vers Excel.

**Démo en ligne : https://assistant-factures.vercel.app**
Le premier chargement peut prendre environ une minute si la démo est en veille.

**.NET 9 · ASP.NET Core · EF Core · PostgreSQL · React · TypeScript · Docker**

## Le problème

Dans une petite entreprise, quelqu'un recopie chaque facture dans un tableur et la compare au bon de commande.
C'est long, et des erreurs passent : facture payée deux fois, total faux, montant différent de la commande,
mauvais fournisseur.

L'application remplit les champs à partir du document et signale ce qui ne va pas. Elle ne décide jamais seule :
valider malgré une alerte, ou rejeter, demande d'écrire un motif.

| Alerte | Ce qui la déclenche |
|---|---|
| Champ manquant | Une valeur n'a pas été lue. Elle reste vide : l'application n'invente rien. |
| Total incohérent | HT + TVA différent du TTC, à plus de 0,02 € |
| Doublon | Même fournisseur et même numéro |
| Fichier déjà déposé | Même fichier (empreinte SHA-256), y compris pour un scan qui n'a pas pu être lu |
| Bon absent ou inconnu | Aucun bon sur la facture, ou numéro introuvable |
| Mauvais fournisseur | Le bon est au nom de quelqu'un d'autre |
| Écart de montant | Le HT ne correspond pas au bon |

## Captures

Captures de la [démo](#démo-publique), avec des factures fictives.

![Liste des factures à vérifier : trois sont en alerte](docs/captures/liste.png)

Le document est à côté des champs. L'erreur est expliquée sous le champ concerné :

![Détail d'une facture dont le total est faux](docs/captures/detail.png)

Sur téléphone, les champs signalés passent en premier :

<img src="docs/captures/telephone.png" alt="Liste et détail sur téléphone" width="620">

## Lancer l'application

Il faut Docker, rien d'autre.

1. Copiez `.env.example` en `.env` et choisissez un mot de passe pour `POSTGRES_PASSWORD`.
2. Lancez :

   ```
   docker compose up -d --build
   ```

3. Ouvrez http://localhost:8080.
4. Importez `donnees-test/bons-commande.csv`, puis déposez les fichiers de `donnees-test/factures/`.

Pour arrêter : `docker compose down`. Les données sont gardées.

> **Il n'y a pas de connexion utilisateur.** N'utilisez que de fausses factures, et ne mettez pas l'application
> en ligne telle quelle. Le site n'écoute que sur votre ordinateur. Pour une version publique, voir
> [Démo publique](#démo-publique).

## Architecture

```mermaid
flowchart LR
    N([Navigateur]) --> S[Site<br/>React, nginx]
    S -- /api --> F[Factures.Api<br/>règles, validation, export]
    F --> P[(PostgreSQL)]
    F --> D[/Documents déposés/]
    F -- HTTP --> L[Lecture.Api<br/>lit le document]
    L -. "facultatif" .-> C[API Anthropic]
```

Lecture.Api n'est joignable que par Factures.Api. Dans Factures, les dépendances vont toujours vers le domaine :

```mermaid
flowchart LR
    Api[Factures.Api] --> App[Application<br/>cas d'usage, interfaces]
    Infra[Infrastructure<br/>EF Core, disque, HTTP] --> App
    App --> Dom[Domain<br/>règles métier]
    Api -. "injection seulement" .-> Infra
```

## Choix techniques

- **Clean Architecture pour Factures.** Les règles métier n'ont aucune dépendance : elles se testent sans base ni
  serveur. Lecture.Api, qui n'a ni base ni règle métier, reste un simple projet.
- **Deux services.** La lecture peut changer ou tomber en panne sans toucher aux factures. Dans ce cas, le dépôt est
  refusé avec un message, et rien n'est enregistré à moitié.
- **Deux lecteurs derrière une même interface.** `LecteurLocal` lit le texte des PDF sur place. `LecteurClaude`,
  facultatif, complète les scans et les PDF mal lus. Le texte d'une facture est traité comme une donnée, jamais
  comme une instruction, et chaque réponse est vérifiée.
- **Modifications simultanées.** Si deux personnes modifient la même facture, la seconde est prévenue au lieu
  d'écraser la première (colonne `xmin` de PostgreSQL).
- **Doublons enregistrés, pas bloqués.** L'index n'est pas unique : c'est à l'humain de trancher.
- **Argent en `decimal`**, enregistré en `numeric(18,2)`. Un montant ambigu comme `1,234` est refusé à l'import.
- **Fichiers.** Le type est vérifié sur le contenu, pas sur le nom, et le nom reçu ne sert jamais de chemin.
  L'export neutralise les textes qu'Excel exécuterait comme des formules.
- **Tests sur un vrai PostgreSQL**, pas sur une base simulée.
- **Peu de dépendances.** Le site n'utilise que React : ni routeur, ni bibliothèque de composants.

## Qualité de la lecture

30 fausses factures, 3 modèles de mise en page. Les règles de `LecteurLocal` ont été écrites avec les modèles A et B
seulement, puis figées. Le modèle C a été mis de côté pour savoir ce que donnerait une facture inconnue.

| Factures | Champs justes | Champs **faux** | Champs vides |
|---|---|---|---|
| Modèles connus, A et B (18) | 100 % | **0 %** | 0 % |
| **Modèle inconnu, C (9)** | **16 %** | **0 %** | **84 %** |
| Scans (3) | 0 % | **0 %** | 100 % |

- Le 100 % montre que les règles marchent sur ce qu'elles connaissent. **Le chiffre à retenir pour un nouveau
  fournisseur est 16 %** : la plupart des champs seraient à saisir à la main.
- Un champ faux est plus grave qu'un champ vide, car il peut passer inaperçu. Dans le doute, le lecteur laisse donc
  le champ vide, et une alerte le signale.
- Ces factures sont fabriquées et peu nombreuses. Ces chiffres ne disent pas ce que donneraient de vraies factures.
- **`LecteurClaude` n'a jamais été essayé avec une vraie clé**, seulement avec des réponses simulées. Sa qualité de
  lecture n'est donc pas connue.

Refaire la mesure, depuis `backend/` : `dotnet run --project outils/MesureLecture -- ../donnees-test`

## Limites connues

- **Pas de compte utilisateur** : on ne sait pas qui a validé une facture.
- **Pas de contrôle du cumul sur un bon.** Deux factures de numéros différents, chacune du montant total du bon,
  passent sans alerte. À l'inverse, une commande facturée en plusieurs fois donne toujours une alerte d'écart.
- **Une décision est définitive** : une facture validée ou rejetée ne peut être ni modifiée ni rouverte.
- **Fichier déjà déposé** : seul un fichier identique est reconnu. La même facture scannée deux fois donne deux
  fichiers différents. Les factures déposées avant l'ajout de ce contrôle n'ont pas d'empreinte.
- **.NET 9 n'est plus supporté depuis novembre 2026.** Il a été choisi pour Visual Studio 2022. La migration vers
  .NET 10 est prévue.

## Démo publique

Avec `DEMO=true`, l'application peut être mise en ligne sans compte utilisateur :

- **Aucun fichier personnel.** Le visiteur choisit parmi 6 factures d'exemple. Le serveur refuse tout dépôt de
  fichier et tout import.
- **Un espace déjà rempli.** Il contient une facture correcte, un calcul faux et un doublon. « Recommencer la démo »
  revient à cet état. Ces 4 factures sont créées sans passer par la lecture, pour ouvrir l'espace vite ; celles que le
  visiteur dépose sont vraiment lues.
- **Un espace par visiteur.** Un identifiant tiré au hasard est rangé dans un cookie que les scripts ne peuvent pas
  lire. La base n'en garde que l'empreinte. Le filtre est posé dans le `DbContext`, donc aucune requête ne peut
  l'oublier, et des tests d'isolation couvrent toutes les routes.
- **Des limites.** Espaces effacés après 24 h, 20 dépôts par espace, 120 requêtes par minute et par visiteur.
- **Lecture locale seulement**, même si une clé API est présente.
- **Une lecture par IA simulée**, pour l'exemple « Scan » uniquement. Un bouton remplit les champs avec des valeurs
  écrites à l'avance : aucune IA n'est appelée, et une étiquette « SIMULATION » le dit à l'écran. Rien n'est
  enregistré tant que le visiteur ne clique pas sur Enregistrer. La vraie lecture par IA (`LecteurClaude`) est codée,
  mais testée seulement avec des réponses simulées : cet exemple ne prouve donc pas sa qualité.

L'essayer sur son PC (même fichier `.env`), puis ouvrir http://localhost:8090 :

```
docker compose -f docker-compose.demo.yml up -d --build
```

Elle est prévue pour trois offres gratuites :

```mermaid
flowchart LR
    N([Navigateur]) --> V[Vercel<br/>site]
    V -- "/api, même adresse" --> R[Render, un seul conteneur<br/>Factures.Api et Lecture.Api]
    R --> B[(Neon<br/>PostgreSQL)]
```

- Pour le navigateur, le site et l'API ont la même adresse. Le cookie n'est donc pas un cookie tiers, que Safari
  bloquerait.
- L'offre gratuite de Render endort l'API après 15 minutes sans visite. Le site s'affiche quand même tout de suite,
  et prévient que la démo se réveille.
- Les iPhone n'affichent pas les PDF dans une page. Les factures d'exemple existent donc aussi en image, dans
  `frontend/public/exemples` : elles sont à refaire si les PDF changent.
- Les compteurs de requêtes sont en mémoire : ils repartent de zéro à chaque réveil. Ils freinent les abus, sans
  arrêter une attaque organisée.

Les réglages sont dans `render.yaml`, `frontend/vercel.json` et `demo/`. Les accès à la base se saisissent dans Render.

## Développer

Il faut le SDK .NET 9, Node 22.18 ou plus, et Docker.

1. Démarrez PostgreSQL : `docker compose up -d postgres`.
2. Ouvrez `backend/AssistantFactures.sln` dans Visual Studio, choisissez **Lecture.Api** et **Factures.Api** comme
   projets de démarrage, puis F5. Swagger est sur http://localhost:5001/swagger. Les bons de test sont chargés au
   premier lancement.
3. Depuis `frontend/` : `npm install`, puis `npm run dev`. Le site est sur http://localhost:5173.

| Action | Commande |
|---|---|
| Tests .NET (PostgreSQL démarré) | `dotnet test`, depuis `backend/` |
| Tests du site | `npm test`, depuis `frontend/` |
| Ajouter une migration, depuis `backend/` | `dotnet tool restore` puis `dotnet ef migrations add Nom -p src/Factures/Factures.Infrastructure -s src/Factures/Factures.Api -o Persistance/Migrations` |
| Recréer les fausses factures (Windows) | `dotnet run --project outils/GenerateurFactures -- ../donnees-test`, depuis `backend/` |

`backend/global.json` fixe le SDK : lancez les commandes `dotnet` depuis `backend/`. Le développement et Docker
utilisent deux bases séparées sur le même serveur PostgreSQL.

### Activer LecteurClaude

Il faut **à la fois** `LECTEUR=Claude` et `ANTHROPIC_API_KEY` dans `.env`. L'API est payante. Le modèle se règle avec
`CLAUDE_MODELE`.

| Réglage | Documents envoyés à Anthropic |
|---|---|
| `LECTEUR=Local` (par défaut) | **Aucun**, même si une clé existe |
| `LECTEUR=Claude` | Scans, photos, et PDF où un champ obligatoire est resté vide |

Les valeurs lues sur place sont gardées. Si les deux lecteurs se contredisent, le champ reste vide.

## Polices

Archivo Black et DM Sans sont hébergées dans le projet, sous licence SIL Open Font. Les licences sont dans
`frontend/src/polices`.

## Comment ce projet a été fait

Le projet a été développé avec [Claude Code](https://claude.com/claude-code), l'assistant de programmation
d'Anthropic. J'ai défini le besoin, l'architecture et les règles métier, validé chaque étape et testé l'application.
Le code a été écrit par l'assistant.
