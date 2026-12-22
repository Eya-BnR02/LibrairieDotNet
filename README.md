# Librairie : gestion de librairie (vente et location)

Projet de développement web en **ASP.NET Core MVC (.NET 10)**, réalisé en groupe de 4.
Librairie mixte : livres papier et numériques, à vendre ou à louer.

## Équipe et modules

| Membre | Module |
|---|---|
| Eya Ben Rebah | Fondations, template, authentification, gestion des utilisateurs, Git |
| Sharaf Ouertani | Catalogue (livres, auteurs, catégories, exemplaires, avis, livres numériques) |
| Dhia Dahmen | Locations (cycle de location, retours, retards, liste d'attente, rappels) |
| Amine Rebaya | Achats (panier, commandes, paiement, factures) et statistiques admin |

## Comment les modules s'assemblent

```
                 ┌────────────── Catalogue (Sharaf) ──────────────┐
                 │  Livre, Auteur, Categorie, Exemplaire, Avis     │
                 │  CatalogueService : un seul point d'accès       │
                 └───────┬─────────────────────────┬───────────────┘
        ICatalogueService│ (prix de vente)         │ICatalogueLocation (stock louable)
                 ┌───────▼────────┐       ┌────────▼────────┐
                 │ Achats (Amine) │       │ Locations (Dhia)│
                 │ panier, factures│      │ retraits, retards│
                 └───────┬────────┘       └────────┬────────┘
                         └──── ICatalogueGestion.PeutLireAsync ────┘
                               (lecteur PDF : livre acheté OU loué en cours)
```

- Les achats et les locations ne lisent **jamais** directement les tables du catalogue : ils passent par `ICatalogueService` et `ICatalogueLocation`, implémentés tous les deux par `CatalogueService`.
- Une commande ou une location garde une **copie du titre** (et du prix) : l'historique ne change pas si le livre est modifié ou archivé. Un livre n'est jamais supprimé, il est **archivé**.
- Le **lecteur PDF** (`/Lecteur`) autorise un client s'il a acheté le livre numérique, ou s'il le loue encore (le module Locations vérifie la date d'échéance).
- Les **tableaux de bord** (`/Admin` et `/Client`) affichent les chiffres des trois modules.
- Au premier lancement en développement, 3 livres de démonstration (ids 1, 2 et 3) sont créés, avec leurs exemplaires et un PDF d'essai.

## Architecture

```
src/
├── Librairie.Domain          Entités (ApplicationUser...) et constantes (Roles)
├── Librairie.Application     Interfaces et services métier (IEmailService, ISmsService...)
├── Librairie.Infrastructure  EF Core (AppDbContext), migrations, seed, e-mail/SMS
└── Librairie.Web             MVC : contrôleurs, vues, areas Admin et Client
```

Le site public (`/`) est servi par `Controllers/` et `Views/`. L'espace d'administration est dans `Areas/Admin` (rôles Admin et Employe) et l'espace client dans `Areas/Client` (rôle Client).

## Lancer le projet

Prérequis : **SDK .NET 10** et SQL Server (LocalDB est inclus avec Visual Studio).

### Le plus simple (Windows)

Double-cliquez sur **`Lancer.bat`**. Il restaure les paquets, compile, crée la migration initiale (la première fois), puis démarre le site et ouvre le navigateur. En cas d'erreur de compilation, la fenêtre reste ouverte pour que vous puissiez lire le message.

Pour obtenir un **dossier exécutable** (sans Visual Studio), double-cliquez sur **`Publier.bat`** : il crée le dossier `Publie/`, qui se lance avec `Publie\Demarrer.bat` (site sur http://localhost:5080).

### À la main

```bash
dotnet tool restore                            # installe dotnet-ef 10 (défini dans .config/dotnet-tools.json)
dotnet restore Librairie.sln
dotnet build Librairie.sln --no-restore
dotnet ef migrations add InitialCreate -p src/Librairie.Infrastructure -s src/Librairie.Web -o Data/Migrations --no-build
dotnet run --project src/Librairie.Web --launch-profile https --no-build
```

Les migrations (`InitialCreate`, `AjoutAchats`, `AjoutLocations`, `AjoutCatalogue`) sont déjà dans Git : il suffit de faire `git pull` puis `Lancer.bat`. La base est créée et mise à jour automatiquement au démarrage.

Au démarrage, l'application applique les migrations, crée les rôles `Admin`, `Employe`, `Client` et, en développement, un compte admin :

- E-mail : `admin@librairie.local`
- Mot de passe : `Admin@12345` (défini dans `appsettings.Development.json`, développement uniquement)

L'application est disponible sur https://localhost:7080.

### E-mails et SMS en développement

Par défaut, les e-mails (liens de confirmation) et les SMS (codes à 6 chiffres) ne sont **pas envoyés** : ils sont affichés dans la console où tourne `dotnet run`.

- **Vrais e-mails** : mettre `Smtp:Enabled` à `true` et renseigner les identifiants avec les secrets utilisateur (jamais dans Git) :
  `dotnet user-secrets set "Smtp:User" "..." --project src/Librairie.Web` puis `Smtp:Password`.
- **Vrais SMS** : créer une classe qui implémente `ISmsService` (Twilio, Vonage...) et la brancher dans `Infrastructure/DependencyInjection.cs`.

## Parcours d'authentification

> **Mode développement** : sans serveur SMTP, aucun e-mail n'est envoyé. La page « Vérifiez votre e-mail » affiche un bouton **Confirmer mon compte maintenant** (le lien court est aussi dans le terminal, `[LIEN] ...`). Ces raccourcis (`DevConfirm`, `DevReset`) sont refusés hors environnement Development ou avec un vrai SMTP.
> Dans `appsettings.Development.json`, `Verification:AutoConfirmPhone = true` fait que ce clic valide aussi le téléphone et ramène à la connexion.
> Pour tester l'étape du code SMS (démo au prof), mettre `false`. Dans `appsettings.json` (production), c'est `false` par défaut.


1. Inscription (rôle `Client` par défaut) puis e-mail de confirmation.
2. Clic sur le lien puis code SMS à 6 chiffres.
3. Connexion possible seulement une fois l'e-mail **et** le téléphone vérifiés.
4. Redirection selon le rôle : Admin/Employe vers `/Admin`, Client vers `/Client`.

Autres fonctions : mot de passe oublié, profil (changement de numéro avec nouvelle vérification), changement de mot de passe, gestion des utilisateurs par l'admin (rôle, activation/désactivation).

## Règles de travail en équipe

### Git

| Branche | Rôle |
|---|---|
| `main` | Version stable, protégée (fusion par Eya uniquement) |
| `develop` | Intégration : toutes les fonctionnalités arrivent ici |
| `feature/<module>` | Une branche par fonctionnalité (`feature/catalogue`, `feature/locations`, `feature/achats`) |

1. `git checkout develop && git pull`
2. `git checkout -b feature/mon-module`
3. Commits petits et clairs : `feat: ...`, `fix: ...`
4. Pull request vers `develop`, relue par Eya.

### Où ajouter votre code (pour éviter les conflits)

| Besoin | Où |
|---|---|
| Nouvelle entité | `Librairie.Domain/Entities/` |
| `DbSet` | `Infrastructure/Data/AppDbContext.cs` (une ligne par entité) |
| Service métier | Interface dans `Application/Interfaces/`, implémentation dans `Infrastructure/Services/`, enregistrement dans `DependencyInjection.cs` |
| Contrôleurs admin | `Web/Areas/Admin/Controllers/` avec `[Area("Admin")]` |
| Contrôleurs client | `Web/Areas/Client/Controllers/` avec `[Area("Client")]` |
| Pages publiques (catalogue) | `Web/Controllers/` et `Web/Views/` |
| Liens de menu | Votre fichier `_Menu<Module>.cshtml` dans `Areas/Admin/Views/Shared` et `Areas/Client/Views/Shared` (menu public : `Views/Shared/_NavCatalogue.cshtml`) |

**Migrations** : après avoir modifié le modèle, créez la migration sur votre branche (`dotnet ef migrations add NomMigration -p src/Librairie.Infrastructure -s src/Librairie.Web -o Data/Migrations`). En cas de conflit de migrations après une fusion, prévenez Eya.

**Layout** : ne modifiez pas `_Layout`, `_AdminLayout`, `_ClientLayout` ni `site.css` sans passer par Eya.

## À améliorer plus tard

- Limiter les tentatives de saisie du code SMS et les renvois (protection contre les abus).
- Brancher un vrai fournisseur SMS.
- Tests unitaires sur les règles métier.
- Messages de validation côté client en français (localisation).
